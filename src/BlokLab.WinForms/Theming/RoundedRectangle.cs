// Biblioteka jakości rysowania.
using System.Drawing.Drawing2D;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>Rounded rectangles for cards, fields and chips (corner radius <see cref="Theme.Radius"/> on the website).</summary>
// Zaokrąglone prostokąty i fale (klasa statyczna).
internal static class RoundedRectangle
{
    /// <summary>The outline of <paramref name="bounds"/> with corners of <paramref name="radius"/> pixels.</summary>
    // Ścieżka zaokrąglonego prostokąta.
    public static GraphicsPath Path(RectangleF bounds, float radius)
    {
        // Ścieżka.
        var path = new GraphicsPath();
        // Średnica rogu.
        float d = Math.Min(2 * radius, Math.Min(bounds.Width, bounds.Height));
        // Bez zaokrąglenia…
        if (d <= 0)
        {
            // …prostokąt…
            path.AddRectangle(bounds);
            // …ścieżka.
            return path;
        }

        // Lewy górny róg.
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        // Prawy górny.
        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        // Prawy dolny.
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        // Lewy dolny.
        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
        // Zamykamy.
        path.CloseFigure();
        // Ścieżka.
        return path;
    }

    /// <summary>Fills a rounded rectangle and draws its border inside it (anti-aliased).</summary>
    // Rysuje zaokrąglony prostokąt z ramką.
    public static void Paint(Graphics g, Rectangle bounds, float radius, Color fill, Color border, float borderWidth)
    {
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Obszar wewnątrz ramki.
        RectangleF inner = new(bounds.X + (borderWidth / 2), bounds.Y + (borderWidth / 2), bounds.Width - borderWidth - 1, bounds.Height - borderWidth - 1);
        // Ścieżka.
        using GraphicsPath path = Path(inner, radius);
        // Pędzel…
        using (var brush = new SolidBrush(fill))
        {
            // …wypełniamy.
            g.FillPath(brush, path);
        }

        // Jest ramka…
        if (borderWidth > 0)
        {
            // …pióro…
            using var pen = new Pen(border, borderWidth);
            // …rysujemy.
            g.DrawPath(pen, path);
        }
    }

    /// <summary>A wavy line from <paramref name="left"/> to <paramref name="right"/> at <paramref name="y"/>, like a spelling mark.</summary>
    // Rysuje falistą linię (podkreślenie błędu).
    public static void Wave(Graphics g, Color color, float left, float right, float y, float amplitude, float width)
    {
        // Pusta…
        if (right <= left)
        {
            // …koniec.
            return;
        }

        // Krok.
        float step = Math.Max(2F, amplitude * 2);
        // Punkty.
        var points = new List<PointF>();
        // Dla każdego kroku…
        for (float x = left, i = 0; x <= right + 0.01F; x += step, i++)
        {
            // …punkt góra/dół.
            points.Add(new PointF(Math.Min(x, right), y + (i % 2 == 0 ? 0 : amplitude)));
        }

        // Za mało…
        if (points.Count < 2)
        {
            // …drugi punkt.
            points.Add(new PointF(right, y + amplitude));
        }

        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Pióro.
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        // Linia.
        g.DrawLines(pen, [.. points]);
    }
}
