using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Icons;

/// <summary>
/// Line icons of the toolbar drawn in code (UX-022): one stroke width, one colour, a 24 × 24 design space that scales to any size
/// and works on a light and on a dark background, because the caller chooses the colour.
/// </summary>
public static class ToolIcons
{
    private const float Space = 24F;

    /// <summary>Draws <paramref name="icon"/> into <paramref name="area"/> (kept square, centred) in <paramref name="ink"/>.</summary>
    public static void Draw(Graphics g, RectangleF area, ToolIcon icon, Color ink)
    {
        ArgumentNullException.ThrowIfNull(g);
        float side = Math.Min(area.Width, area.Height);
        float k = side / Space;
        float left = area.X + ((area.Width - side) / 2);
        float top = area.Y + ((area.Height - side) / 2);
        SmoothingMode before = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(ink, Math.Max(1.2F, 1.8F * k)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        PointF P(float x, float y) => new(left + (x * k), top + (y * k));
        void Line(params (float X, float Y)[] points) => g.DrawLines(pen, [.. points.Select(point => P(point.X, point.Y))]);
        void Box(float x, float y, float w, float h) => g.DrawRectangle(pen, left + (x * k), top + (y * k), w * k, h * k);

        switch (icon)
        {
            case ToolIcon.New:
                // A sheet with a folded corner and a plus.
                Line((14, 3), (6, 3), (6, 21), (18, 21), (18, 7), (14, 3), (14, 7), (18, 7));
                Line((12, 11), (12, 17));
                Line((9, 14), (15, 14));
                break;
            case ToolIcon.Open:
                // An open folder.
                Line((3, 19), (3, 6), (9, 6), (11, 8), (19, 8), (19, 11));
                Line((3, 19), (6, 11), (22, 11), (19, 19), (3, 19));
                break;
            case ToolIcon.Save:
                // A floppy disk.
                Line((4, 4), (17, 4), (20, 7), (20, 20), (4, 20), (4, 4));
                Box(8, 4, 8, 5);
                Box(7, 13, 10, 7);
                break;
            case ToolIcon.Undo:
                Line((9, 6), (4, 11), (9, 16));
                Line((4, 11), (14, 11), (19, 13), (20, 18));
                break;
            case ToolIcon.Redo:
                Line((15, 6), (20, 11), (15, 16));
                Line((20, 11), (10, 11), (5, 13), (4, 18));
                break;
            case ToolIcon.Photo:
                // A camera.
                Line((3, 8), (7, 8), (9, 5), (15, 5), (17, 8), (21, 8), (21, 19), (3, 19), (3, 8));
                g.DrawEllipse(pen, left + (8 * k), top + (9 * k), 8 * k, 8 * k);
                break;
            default:
                // A play triangle: solve.
                Line((7, 4), (19, 12), (7, 20), (7, 4));
                break;
        }

        g.SmoothingMode = before;
    }

    /// <summary>A new transparent square bitmap with the icon; the caller disposes it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not between 12 and 512.</exception>
    public static Bitmap Render(ToolIcon icon, int size, Color ink)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 12);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 512);
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bitmap);
        Draw(g, new RectangleF(0, 0, size, size), icon, ink);
        return bitmap;
    }
}
