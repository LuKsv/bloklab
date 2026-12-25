// Biblioteka grafiki.
using System.Drawing.Drawing2D;

// Przestrzeń nazw ikon.
namespace BlokLab.WinForms.Icons;

/// <summary>
/// Line icons of the toolbar drawn in code (UX-022): one stroke width, one colour, a 24 × 24 design space that scales to any size
/// and works on a light and on a dark background, because the caller chooses the colour.
/// </summary>
// Ikony paska narzędzi (klasa statyczna).
public static class ToolIcons
{
    // Siatka rysunku.
    private const float Space = 24F;

    /// <summary>Draws <paramref name="icon"/> into <paramref name="area"/> (kept square, centred) in <paramref name="ink"/>.</summary>
    // Rysuje ikonę.
    public static void Draw(Graphics g, RectangleF area, ToolIcon icon, Color ink)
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

        // Według ikony…
        switch (icon)
        {
            // …nowy…
            case ToolIcon.New:
                // A sheet with a folded corner and a plus.
                Line((14, 3), (6, 3), (6, 21), (18, 21), (18, 7), (14, 3), (14, 7), (18, 7));
                // …plus (pion)…
                Line((12, 11), (12, 17));
                // …plus (poziom)…
                Line((9, 14), (15, 14));
                // …koniec…
                break;
            // …otwórz…
            case ToolIcon.Open:
                // An open folder.
                Line((3, 19), (3, 6), (9, 6), (11, 8), (19, 8), (19, 11));
                // …przód teczki…
                Line((3, 19), (6, 11), (22, 11), (19, 19), (3, 19));
                // …koniec…
                break;
            // …zapisz…
            case ToolIcon.Save:
                // A floppy disk.
                Line((4, 4), (17, 4), (20, 7), (20, 20), (4, 20), (4, 4));
                // …etykieta…
                Box(8, 4, 8, 5);
                // …osłona…
                Box(7, 13, 10, 7);
                // …koniec…
                break;
            // …cofnij…
            case ToolIcon.Undo:
                // …grot…
                Line((9, 6), (4, 11), (9, 16));
                // …łuk…
                Line((4, 11), (14, 11), (19, 13), (20, 18));
                // …koniec…
                break;
            // …ponów…
            case ToolIcon.Redo:
                // …grot…
                Line((15, 6), (20, 11), (15, 16));
                // …łuk…
                Line((20, 11), (10, 11), (5, 13), (4, 18));
                // …koniec…
                break;
            // …zdjęcie…
            case ToolIcon.Photo:
                // A camera.
                Line((3, 8), (7, 8), (9, 5), (15, 5), (17, 8), (21, 8), (21, 19), (3, 19), (3, 8));
                // …obiektyw…
                g.DrawEllipse(pen, left + (8 * k), top + (9 * k), 8 * k, 8 * k);
                // …koniec…
                break;
            // …rozwiąż…
            default:
                // A play triangle: solve.
                Line((7, 4), (19, 12), (7, 20), (7, 4));
                // …koniec.
                break;
        }

        // Przywracamy.
        g.SmoothingMode = before;
    }

    /// <summary>A new transparent square bitmap with the icon; the caller disposes it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not between 12 and 512.</exception>
    // Rysuje ikonę do obrazu.
    public static Bitmap Render(ToolIcon icon, int size, Color ink)
    {
        // Nie za mała.
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 12);
        // Nie za duża.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 512);
        // Obraz.
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        // Grafika.
        using Graphics g = Graphics.FromImage(bitmap);
        // Rysujemy.
        Draw(g, new RectangleF(0, 0, size, size), icon, ink);
        // Obraz.
        return bitmap;
    }
}
