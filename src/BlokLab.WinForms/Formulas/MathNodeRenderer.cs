// Biblioteki grafiki i tekstu; potem wzory.
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>Draws formulas with GDI+: <see cref="MathLayout"/> places them, this class paints the boxes.</summary>
// Mierzy i rysuje wzory; realizuje IDisposable (zwalnia czcionki).
public sealed class MathNodeRenderer : IDisposable
{
    // Czcionka.
    private readonly GdiMathFont _font;
    // Układanie wzorów.
    private readonly MathLayout _layout;

    /// <summary>A renderer with the formula font (Cambria Math).</summary>
    // Konstruktor.
    public MathNodeRenderer()
    {
        // Czcionka wzorów.
        _font = new GdiMathFont();
        // Układanie z tą czcionką.
        _layout = new MathLayout(_font);
    }

    /// <summary>The colour of a new part of a formula (a substituted value, a new coefficient): <c>HlNew</c> of the palette.</summary>
    // Kolor nowej części.
    public Color NewColour { get; set; } = Color.FromArgb(46, 125, 50);

    /// <summary>The colour of a part that goes away in the next row: <c>HlReplaced</c> of the palette.</summary>
    // Kolor części zastąpionej.
    public Color ReplacedColour { get; set; } = Color.FromArgb(198, 40, 40);

    /// <summary>The colour of a note mark: <c>HlAffected</c> of the palette.</summary>
    // Kolor uwagi.
    public Color NoteColour { get; set; } = Color.FromArgb(239, 108, 0);

    /// <summary>In high contrast a mark is only underlined, without the tint (LDZ-008).</summary>
    // Tylko podkreślenie.
    public bool UnderlineOnly { get; set; }

    /// <summary>The boxes of <paramref name="node"/> at <paramref name="size"/> pixels per em (see <see cref="MathLayout.Layout"/>).</summary>
    // Mierzy wzór.
    public MathBox Measure(MathNode node, float size, bool block = false) => _layout.Layout(node, size, block);

    /// <summary>The boxes of <paramref name="node"/> shrunk to fit <paramref name="area"/> (see <see cref="MathLayout.LayoutToFit"/>).</summary>
    // Mierzy wzór dopasowany do obszaru.
    public MathBox MeasureToFit(MathNode node, SizeF area, float size, float minimumSize = MathLayout.MinimumSize, bool display = false) =>
        _layout.LayoutToFit(node, area, size, minimumSize, display);

    /// <summary>Draws <paramref name="box"/> with the left end of its baseline at <paramref name="origin"/>.</summary>
    // Rysuje ułożony wzór.
    public void Draw(Graphics g, MathBox box, PointF origin, Color color)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(box);
        // Zapamiętujemy stan grafiki.
        GraphicsState state = g.Save();
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Dokładne piksele.
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        // Wygładzony tekst.
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        // Pędzel.
        using var brush = new SolidBrush(color);
        // Lekkie tło.
        using var lightTint = new SolidBrush(Color.FromArgb(34, color));
        // Mocne tło.
        using var strongTint = new SolidBrush(Color.FromArgb(78, color));
        // Dla każdego elementu rysunku…
        foreach (MathPrimitive item in box.Items)
        {
            // …według rodzaju…
            switch (item)
            {
                // …tło…
                case MathPrimitive.Tint tint:
                    // …prostokąt…
                    g.FillRectangle(tint.Strong ? strongTint : lightTint, origin.X + tint.X, origin.Y + tint.Top, tint.Width, tint.Height);
                    // …koniec.
                    break;
                // Tekst…
                case MathPrimitive.TextRun t:
                    // …rysujemy…
                    _font.Draw(g, t.Text, t.Size, origin.X + t.X, origin.Y + t.Baseline, brush);
                    // …koniec.
                    break;
                // Kreska ułamka…
                case MathPrimitive.Bar b:
                    // Fraction bars on whole pixels, so that they stay sharp.
                    float top = MathF.Round(origin.Y + b.Top);
                    // …grubość co najmniej piksel…
                    float thickness = MathF.Max(1F, MathF.Round(b.Thickness));
                    // …prostokąt…
                    g.FillRectangle(brush, origin.X + b.X, top, b.Width, thickness);
                    // …koniec.
                    break;
                // Nawias okrągły…
                case MathPrimitive.Fence f:
                    // …kształt…
                    using (GraphicsPath path = FencePath(f, origin))
                    {
                        // …wypełniamy…
                        g.FillPath(brush, path);
                    }

                    // …koniec.
                    break;
                // Nawias kwadratowy…
                case MathPrimitive.SquareBracket q:
                    // …rysujemy…
                    DrawSquareBracket(g, brush, q, origin);
                    // …koniec.
                    break;
                // Pierwiastek…
                case MathPrimitive.Radical r:
                    // …rysujemy…
                    DrawRadical(g, color, r, origin);
                    // …koniec.
                    break;
                // Przekreślenie…
                case MathPrimitive.Strike k:
                    // …pióro…
                    using (var pen = new Pen(color, MathF.Max(1F, k.Stroke)))
                    {
                        // …linia…
                        g.DrawLine(pen, origin.X + k.X, origin.Y + k.Y, origin.X + k.X + k.Dx, origin.Y + k.Y + k.Dy);
                    }

                    // …koniec.
                    break;
                // Ramka…
                case MathPrimitive.Frame f:
                    // …pióro…
                    using (var pen = new Pen(color, MathF.Max(1F, f.Stroke)))
                    {
                        // …prostokąt…
                        g.DrawRectangle(pen, origin.X + f.X, MathF.Round(origin.Y + f.Top), f.Width, f.Height);
                    }

                    // …koniec.
                    break;
                // Znacznik…
                case MathPrimitive.Mark m:
                    // …rysujemy…
                    DrawMark(g, m, origin);
                    // …koniec.
                    break;
            }
        }

        // Przywracamy stan.
        g.Restore(state);
    }

    // The root sign: the tick, the stroke down and up, and the bar over the radicand (one connected line).
    private static void DrawRadical(Graphics g, Color color, MathPrimitive.Radical r, PointF origin)
    {
        // Lewa krawędź.
        float left = origin.X + r.X;
        // Góra.
        float top = origin.Y + r.Top;
        // Dół.
        float bottom = origin.Y + r.Bottom;
        // Wysokość.
        float h = bottom - top;
        // Pióro.
        using var pen = new Pen(color, MathF.Max(1F, r.Stroke)) { LineJoin = LineJoin.Miter };
        // Linia łamana znaku pierwiastka.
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
    private void DrawMark(Graphics g, MathPrimitive.Mark m, PointF origin)
    {
        // Kolor rodzaju: nowy, zastąpiony, dotknięty (z palety).
        Color colour = m.Kind switch
        {
            // Nowy.
            HighlightKind.New => NewColour,
            // Zastąpiony.
            HighlightKind.Replaced => ReplacedColour,
            // Inny.
            _ => NoteColour,
        };
        // Pędzel tła.
        using var tint = new SolidBrush(Color.FromArgb(48, colour));
        // Pędzel podkreślenia.
        using var line = new SolidBrush(colour);
        // X.
        float x = origin.X + m.X;
        // Góra.
        float top = origin.Y + m.Top;
        // Tło (w wysokim kontraście bez tła)…
        if (!UnderlineOnly)
        {
            // …rysujemy.
            g.FillRectangle(tint, x, top, m.Width, m.Height);
        }

        // Podkreślenie (w wysokim kontraście grubsze).
        float thickness = UnderlineOnly ? 2.5F : 1.5F;
        // Rysujemy.
        g.FillRectangle(line, x, top + m.Height - thickness, m.Width, thickness);
    }

    // A square bracket: a vertical stroke on the outer side and two serifs pointing at the content.
    private static void DrawSquareBracket(Graphics g, Brush brush, MathPrimitive.SquareBracket q, PointF origin)
    {
        // Lewa krawędź.
        float left = origin.X + q.X;
        // Góra.
        float top = MathF.Round(origin.Y + q.Top);
        // Dół.
        float bottom = MathF.Round(origin.Y + q.Bottom);
        // Grubość pionu.
        float stroke = MathF.Max(1F, MathF.Round(q.Stroke));
        // Grubość poprzeczek.
        float serif = MathF.Max(1F, MathF.Round(q.Stroke * 0.8F));
        // Położenie pionu.
        float stem = q.Opening ? left + (q.Width * 0.25F) : left + (q.Width * 0.75F) - stroke;
        // Lewa krawędź poprzeczek.
        float serifLeft = q.Opening ? stem : left + (q.Width * 0.15F);
        // Szerokość poprzeczek.
        float serifWidth = q.Opening ? (left + (q.Width * 0.85F)) - stem : (stem + stroke) - serifLeft;
        // Pion.
        g.FillRectangle(brush, stem, top, stroke, bottom - top);
        // Poprzeczka górna.
        g.FillRectangle(brush, serifLeft, top, serifWidth, serif);
        // Poprzeczka dolna.
        g.FillRectangle(brush, serifLeft, bottom - serif, serifWidth, serif);
    }

    // A parenthesis as a crescent: an outer and an inner curve, thickest in the middle, like the font glyph.
    private static GraphicsPath FencePath(MathPrimitive.Fence f, PointF origin)
    {
        // Lewa krawędź.
        float left = origin.X + f.X;
        // Góra.
        float top = origin.Y + f.Top;
        // Dół.
        float bottom = origin.Y + f.Bottom;
        // Środek.
        float middle = (top + bottom) / 2;
        // Wcięcie.
        float inset = f.Width * 0.22F;
        // Opening: ends on the right, belly on the left; closing: mirrored.
        float ends = f.Opening ? left + f.Width - inset : left + inset;
        // Zewnętrzny łuk.
        float outer = f.Opening ? left + inset - (f.Width * 0.35F) : left + f.Width - inset + (f.Width * 0.35F);
        // Wewnętrzny łuk.
        float inner = f.Opening ? outer + (2.2F * f.Stroke) : outer - (2.2F * f.Stroke);
        // Ścieżka.
        var path = new GraphicsPath();
        // Łuk zewnętrzny.
        path.AddBezier(ends, top, outer, top + ((middle - top) * 0.45F), outer, bottom - ((bottom - middle) * 0.45F), ends, bottom);
        // Łuk wewnętrzny.
        path.AddBezier(ends, bottom, inner, bottom - ((bottom - middle) * 0.45F), inner, top + ((middle - top) * 0.45F), ends, top);
        // Zamykamy kształt.
        path.CloseFigure();
        // Ścieżka.
        return path;
    }

    /// <inheritdoc/>
    // Zwalnia czcionkę.
    public void Dispose() => _font.Dispose();
}
