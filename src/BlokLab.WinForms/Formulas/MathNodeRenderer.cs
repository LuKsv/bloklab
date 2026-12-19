using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.WinForms.Formulas;

/// <summary>Draws formulas with GDI+: <see cref="MathLayout"/> places them, this class paints the boxes.</summary>
public sealed class MathNodeRenderer : IDisposable
{
    private readonly GdiMathFont _font;
    private readonly MathLayout _layout;

    /// <summary>A renderer with the formula font (Cambria Math).</summary>
    public MathNodeRenderer()
    {
        _font = new GdiMathFont();
        _layout = new MathLayout(_font);
    }

    /// <summary>The boxes of <paramref name="node"/> at <paramref name="size"/> pixels per em (see <see cref="MathLayout.Layout"/>).</summary>
    public MathBox Measure(MathNode node, float size, bool block = false) => _layout.Layout(node, size, block);

    /// <summary>The boxes of <paramref name="node"/> shrunk to fit <paramref name="area"/> (see <see cref="MathLayout.LayoutToFit"/>).</summary>
    public MathBox MeasureToFit(MathNode node, SizeF area, float size, float minimumSize = MathLayout.MinimumSize, bool display = false) =>
        _layout.LayoutToFit(node, area, size, minimumSize, display);

    /// <summary>Draws <paramref name="box"/> with the left end of its baseline at <paramref name="origin"/>.</summary>
    public void Draw(Graphics g, MathBox box, PointF origin, Color color)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(box);
        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var brush = new SolidBrush(color);
        using var lightTint = new SolidBrush(Color.FromArgb(34, color));
        using var strongTint = new SolidBrush(Color.FromArgb(78, color));
        foreach (MathPrimitive item in box.Items)
        {
            switch (item)
            {
                case MathPrimitive.Tint tint:
                    g.FillRectangle(tint.Strong ? strongTint : lightTint, origin.X + tint.X, origin.Y + tint.Top, tint.Width, tint.Height);
                    break;
                case MathPrimitive.TextRun t:
                    _font.Draw(g, t.Text, t.Size, origin.X + t.X, origin.Y + t.Baseline, brush);
                    break;
                case MathPrimitive.Bar b:
                    // Fraction bars on whole pixels, so that they stay sharp.
                    float top = MathF.Round(origin.Y + b.Top);
                    float thickness = MathF.Max(1F, MathF.Round(b.Thickness));
                    g.FillRectangle(brush, origin.X + b.X, top, b.Width, thickness);
                    break;
                case MathPrimitive.Fence f:
                    using (GraphicsPath path = FencePath(f, origin))
                    {
                        g.FillPath(brush, path);
                    }

                    break;
                case MathPrimitive.SquareBracket q:
                    DrawSquareBracket(g, brush, q, origin);
                    break;
                case MathPrimitive.Radical r:
                    DrawRadical(g, color, r, origin);
                    break;
                case MathPrimitive.Strike k:
                    using (var pen = new Pen(color, MathF.Max(1F, k.Stroke)))
                    {
                        g.DrawLine(pen, origin.X + k.X, origin.Y + k.Y, origin.X + k.X + k.Dx, origin.Y + k.Y + k.Dy);
                    }

                    break;
                case MathPrimitive.Frame f:
                    using (var pen = new Pen(color, MathF.Max(1F, f.Stroke)))
                    {
                        g.DrawRectangle(pen, origin.X + f.X, MathF.Round(origin.Y + f.Top), f.Width, f.Height);
                    }

                    break;
                case MathPrimitive.Mark m:
                    DrawMark(g, m, origin);
                    break;
            }
        }

        g.Restore(state);
    }

    // The root sign: the tick, the stroke down and up, and the bar over the radicand (one connected line).
    private static void DrawRadical(Graphics g, Color color, MathPrimitive.Radical r, PointF origin)
    {
        float left = origin.X + r.X;
        float top = origin.Y + r.Top;
        float bottom = origin.Y + r.Bottom;
        float h = bottom - top;
        using var pen = new Pen(color, MathF.Max(1F, r.Stroke)) { LineJoin = LineJoin.Miter };
        g.DrawLines(
            pen,
            [
                new PointF(left, top + (0.58F * h)),
                new PointF(left + (0.2F * r.Width), top + (0.52F * h)),
                new PointF(left + (0.5F * r.Width), bottom),
                new PointF(left + r.Width, top),
                new PointF(left + r.Width + r.BarWidth, top),
            ]);
    }

    // A highlight: a light tint of the colour of the kind and an underline of the same colour, so the colour is not the only sign.
    private static void DrawMark(Graphics g, MathPrimitive.Mark m, PointF origin)
    {
        Color colour = m.Kind switch
        {
            HighlightKind.New => Color.FromArgb(46, 125, 50),
            HighlightKind.Replaced => Color.FromArgb(198, 40, 40),
            _ => Color.FromArgb(239, 108, 0),
        };
        using var tint = new SolidBrush(Color.FromArgb(48, colour));
        using var line = new SolidBrush(colour);
        float x = origin.X + m.X;
        float top = origin.Y + m.Top;
        g.FillRectangle(tint, x, top, m.Width, m.Height);
        g.FillRectangle(line, x, top + m.Height - 1.5F, m.Width, 1.5F);
    }

    // A square bracket: a vertical stroke on the outer side and two serifs pointing at the content.
    private static void DrawSquareBracket(Graphics g, Brush brush, MathPrimitive.SquareBracket q, PointF origin)
    {
        float left = origin.X + q.X;
        float top = MathF.Round(origin.Y + q.Top);
        float bottom = MathF.Round(origin.Y + q.Bottom);
        float stroke = MathF.Max(1F, MathF.Round(q.Stroke));
        float serif = MathF.Max(1F, MathF.Round(q.Stroke * 0.8F));
        float stem = q.Opening ? left + (q.Width * 0.25F) : left + (q.Width * 0.75F) - stroke;
        float serifLeft = q.Opening ? stem : left + (q.Width * 0.15F);
        float serifWidth = q.Opening ? (left + (q.Width * 0.85F)) - stem : (stem + stroke) - serifLeft;
        g.FillRectangle(brush, stem, top, stroke, bottom - top);
        g.FillRectangle(brush, serifLeft, top, serifWidth, serif);
        g.FillRectangle(brush, serifLeft, bottom - serif, serifWidth, serif);
    }

    // A parenthesis as a crescent: an outer and an inner curve, thickest in the middle, like the font glyph.
    private static GraphicsPath FencePath(MathPrimitive.Fence f, PointF origin)
    {
        float left = origin.X + f.X;
        float top = origin.Y + f.Top;
        float bottom = origin.Y + f.Bottom;
        float middle = (top + bottom) / 2;
        float inset = f.Width * 0.22F;
        // Opening: ends on the right, belly on the left; closing: mirrored.
        float ends = f.Opening ? left + f.Width - inset : left + inset;
        float outer = f.Opening ? left + inset - (f.Width * 0.35F) : left + f.Width - inset + (f.Width * 0.35F);
        float inner = f.Opening ? outer + (2.2F * f.Stroke) : outer - (2.2F * f.Stroke);
        var path = new GraphicsPath();
        path.AddBezier(ends, top, outer, top + ((middle - top) * 0.45F), outer, bottom - ((bottom - middle) * 0.45F), ends, bottom);
        path.AddBezier(ends, bottom, inner, bottom - ((bottom - middle) * 0.45F), inner, top + ((middle - top) * 0.45F), ends, top);
        path.CloseFigure();
        return path;
    }

    /// <inheritdoc/>
    public void Dispose() => _font.Dispose();
}
