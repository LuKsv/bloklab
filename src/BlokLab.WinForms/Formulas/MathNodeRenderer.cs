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
        foreach (MathPrimitive item in box.Items)
        {
            switch (item)
            {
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
            }
        }

        g.Restore(state);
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
