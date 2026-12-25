// Biblioteka grafiki; potem przestrzeń nazw ekranu startowego.
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Start;

// Przestrzeń nazw ikon.
namespace BlokLab.WinForms.Icons;

/// <summary>
/// Line icons of the sections drawn in code (UX-015): one stroke width, one colour, a 32 × 32 design space that scales from
/// 24 to 128 pixels and more. They work on a light and on a dark background, because the caller chooses the colour.
/// </summary>
// Ikony działów (klasa statyczna).
public static class SectionIcons
{
    // Siatka rysunku.
    private const float Space = 32F;

    /// <summary>Draws the icon of <paramref name="kind"/> into <paramref name="area"/> (kept square, centred) in <paramref name="ink"/>.</summary>
    // Rysuje ikonę działu.
    public static void Draw(Graphics g, RectangleF area, StartSection kind, Color ink)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Bok.
        float side = Math.Min(area.Width, area.Height);
        // Skala.
        float k = side / Space;
        // Lewa.
        float left = area.X + ((area.Width - side) / 2);
        // Góra.
        float top = area.Y + ((area.Height - side) / 2);
        // Poprzednie wygładzanie.
        SmoothingMode before = g.SmoothingMode;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Pióro.
        using var pen = new Pen(ink, Math.Max(1.2F, 1.8F * k)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        // Punkt w skali.
        PointF P(float x, float y) => new(left + (x * k), top + (y * k));
        // Łamana.
        void Line(params (float X, float Y)[] points) => g.DrawLines(pen, [.. points.Select(point => P(point.X, point.Y))]);
        // Prostokąt.
        void Box(float x, float y, float w, float h) => g.DrawRectangle(pen, left + (x * k), top + (y * k), w * k, h * k);

        // Według działu…
        switch (kind)
        {
            // …schematy…
            case StartSection.Blocks:
                // …lewy blok…
                Box(3, 10, 9, 12);
                // …prawy blok…
                Box(20, 10, 9, 12);
                // …linia…
                Line((12, 16), (20, 16));
                // …grot…
                Line((17.5F, 13.5F), (20, 16), (17.5F, 18.5F));
                // …koniec…
                break;
            // …elektryczne…
            case StartSection.Electrical:
                // A loop: a source on the left, a resistor on top, a wire back.
                Line((6, 8), (11, 8), (12.5F, 5), (15.5F, 11), (18.5F, 5), (21.5F, 11), (23, 8), (26, 8), (26, 24), (6, 24), (6, 18));
                // …źródło (dłuższa kreska)…
                Line((2.5F, 18), (9.5F, 18));
                // …(krótsza kreska)…
                Line((4.5F, 14), (7.5F, 14));
                // …przewód…
                Line((6, 14), (6, 8));
                // …koniec…
                break;
            // …mechaniczne…
            case StartSection.Mechanical:
                // A wall, a spring and a damper, a mass.
                Line((4, 5), (4, 27));
                // …sprężyna…
                Line((4, 11), (8, 11), (9.5F, 8), (12, 14), (14.5F, 8), (17, 14), (18.5F, 11), (20, 11));
                // …tłumik: tłok…
                Line((4, 21), (10, 21));
                // …(płytka)…
                Line((10, 18.5F), (10, 23.5F));
                // …(dalej)…
                Line((10, 21), (20, 21));
                // …(cylinder)…
                Line((13, 18.5F), (13, 23.5F));
                // …masa…
                Box(20, 7, 9, 18);
                // …koniec…
                break;
            // …Laplace…
            case StartSection.Laplace:
                // A script L and the two directions of the transform: f(t) → F(s) above, F(s) → f(t) below.
                Line((5, 5), (5, 23), (13, 23));
                // …strzałka w prawo…
                Line((16, 11), (28, 11));
                // …(grot)…
                Line((25, 8), (28, 11), (25, 14));
                // …strzałka w lewo…
                Line((28, 19), (16, 19));
                // …(grot)…
                Line((19, 16), (16, 19), (19, 22));
                // …koniec…
                break;
            // …czas…
            case StartSection.Time:
                // Axes and a step response that settles.
                Line((5, 4), (5, 27), (28, 27));
                // …odpowiedź skokowa…
                Line((5, 27), (11, 27), (11, 9), (15, 6), (19, 11), (23, 9), (27, 10));
                // …koniec…
                break;
            // …częstotliwość…
            default:
                // Axes and a falling amplitude curve (Bode).
                Line((5, 4), (5, 27), (28, 27));
                // …wykres amplitudy…
                Line((5, 9), (14, 9), (18, 12), (23, 21), (28, 24));
                // …(asymptota)…
                Line((5, 17), (9, 17));
                // …koniec.
                break;
        }

        // Przywracamy.
        g.SmoothingMode = before;
    }

    /// <summary>A new transparent square bitmap with the icon; the caller disposes it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not between 16 and 512.</exception>
    // Rysuje ikonę do obrazu.
    public static Bitmap Render(StartSection kind, int size, Color ink)
    {
        // Nie za mała.
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 16);
        // Nie za duża.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 512);
        // Obraz.
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        // Grafika.
        using Graphics g = Graphics.FromImage(bitmap);
        // Rysujemy.
        Draw(g, new RectangleF(0, 0, size, size), kind, ink);
        // Obraz.
        return bitmap;
    }
}
