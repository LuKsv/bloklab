// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw pomocy.
namespace BlokLab.WinForms.Help;

/// <summary>Draws the pictures of the welcome slides in one colour (a line drawing).</summary>
// Rysunki okna powitania (klasa statyczna).
public static class WelcomeArtist
{
    /// <summary>Draws <paramref name="art"/> inside <paramref name="area"/> in <paramref name="color"/>.</summary>
    // Rysuje rysunek.
    public static void Draw(Graphics g, RectangleF area, WelcomeArt art, Color color)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Wygładzanie.
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        // Jednostka.
        float unit = Math.Min(area.Width, area.Height);
        // Grubość.
        float line = Math.Max(2F, unit / 40F);
        // Pióro.
        using var pen = new Pen(color, line) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round };
        // Według rysunku…
        switch (art)
        {
            // …znak…
            case WelcomeArt.Mark:
                // …znak programu…
                BrandMark.Draw(g, new RectangleF(area.X + ((area.Width - unit) / 2), area.Y, unit, unit), BrandStyle.Mono, color);
                // …koniec…
                break;
            // …bloki…
            case WelcomeArt.Blocks:
                // …rysujemy…
                DrawBlocks(g, area, pen);
                // …koniec…
                break;
            // …kartka…
            default:
                // …rysujemy…
                DrawPage(g, area, pen);
                // …koniec.
                break;
        }
    }

    // Rysuje trzy bloki ze strzałkami.
    private static void DrawBlocks(Graphics g, RectangleF area, Pen pen)
    {
        // Szerokość.
        float w = area.Width / 5F;
        // Wysokość.
        float h = Math.Min(area.Height * 0.4F, w * 0.8F);
        // Góra.
        float y = area.Y + ((area.Height - h) / 2);
        // Dla każdego bloku…
        for (int i = 0; i < 3; i++)
        {
            // …x…
            float x = area.X + (w * 0.4F) + (i * w * 1.6F);
            // …prostokąt…
            g.DrawRectangle(pen, x, y, w, h);
            // …nie ostatni…
            if (i < 2)
            {
                // …od…
                float from = x + w;
                // …do…
                float to = x + (w * 1.6F);
                // …linia…
                g.DrawLine(pen, from, y + (h / 2), to, y + (h / 2));
                // …grot (góra)…
                g.DrawLine(pen, to - (w * 0.12F), y + (h / 2) - (w * 0.1F), to, y + (h / 2));
                // …grot (dół).
                g.DrawLine(pen, to - (w * 0.12F), y + (h / 2) + (w * 0.1F), to, y + (h / 2));
            }
        }
    }

    // Rysuje kartkę z tekstem.
    private static void DrawPage(Graphics g, RectangleF area, Pen pen)
    {
        // Wysokość.
        float h = area.Height;
        // Szerokość.
        float w = h * 0.72F;
        // Lewa.
        float x = area.X + ((area.Width - w) / 2);
        // Zagięcie.
        float fold = w * 0.28F;
        // Obrys.
        PointF[] outline = [new(x, area.Y), new(x + w - fold, area.Y), new(x + w, area.Y + fold), new(x + w, area.Y + h), new(x, area.Y + h)];
        // Rysujemy.
        g.DrawPolygon(pen, outline);
        // Zagięty róg.
        g.DrawLines(pen, [new PointF(x + w - fold, area.Y), new PointF(x + w - fold, area.Y + fold), new PointF(x + w, area.Y + fold)]);
        // Dla każdej linii tekstu…
        for (int i = 0; i < 4; i++)
        {
            // …y…
            float lineY = area.Y + (h * (0.45F + (i * 0.12F)));
            // …linia.
            g.DrawLine(pen, x + (w * 0.18F), lineY, x + (w * (i == 3 ? 0.55F : 0.82F)), lineY);
        }
    }
}
