using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Theming;

/// <summary>
/// The program mark drawn in code (D21): two blocks joined by an arrow, on a rounded square.
/// It is drawn in a 32 × 32 design space and scales to any size, so it stays sharp from 16 to 512 pixels.
/// </summary>
public static class BrandMark
{
    /// <summary>The largest size <see cref="Render"/> accepts.</summary>
    public const int MaxSize = 512;

    private const float Space = 32f;
    private const float Corner = 7f;

    /// <summary>Draws the mark into <paramref name="area"/> (the area is kept square, centred).</summary>
    /// <param name="g">Target; its smoothing is set to anti-aliased for the drawing.</param>
    /// <param name="area">Where the mark goes.</param>
    /// <param name="style">Light, dark or one colour.</param>
    /// <param name="mono">The colour of the one-colour mark; ignored for the other styles.</param>
    public static void Draw(Graphics g, RectangleF area, BrandStyle style, Color? mono = null)
    {
        ArgumentNullException.ThrowIfNull(g);
        float side = Math.Min(area.Width, area.Height);
        float scale = side / Space;
        float left = area.X + ((area.Width - side) / 2);
        float top = area.Y + ((area.Height - side) / 2);
        SmoothingMode before = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color glyph = style == BrandStyle.Mono ? mono ?? Color.Black : Color.White;
        if (style != BrandStyle.Mono)
        {
            Color square = (style == BrandStyle.Dark ? Theme.Dark : Theme.Light).Accent;
            using GraphicsPath path = RoundedRectangle.Path(new RectangleF(left, top, side, side), Corner * scale);
            using var fill = new SolidBrush(square);
            g.FillPath(fill, path);
        }

        using var brush = new SolidBrush(glyph);
        g.FillRectangle(brush, left + (4 * scale), top + (10 * scale), 9 * scale, 12 * scale);
        g.FillRectangle(brush, left + (19 * scale), top + (10 * scale), 9 * scale, 12 * scale);
        using var pen = new Pen(glyph, 2 * scale);
        g.DrawLine(pen, left + (13 * scale), top + (16 * scale), left + (17.5f * scale), top + (16 * scale));
        PointF[] head =
        [
            new(left + (19 * scale), top + (16 * scale)),
            new(left + (15.5f * scale), top + (13 * scale)),
            new(left + (15.5f * scale), top + (19 * scale)),
        ];
        g.FillPolygon(brush, head);
        g.SmoothingMode = before;
    }

    /// <summary>A new transparent square bitmap with the mark; the caller disposes it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not between 8 and <see cref="MaxSize"/>.</exception>
    public static Bitmap Render(int size, BrandStyle style, Color? mono = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 8);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, MaxSize);
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bitmap);
        g.Clear(Color.Transparent);
        Draw(g, new RectangleF(0, 0, size, size), style, mono);
        return bitmap;
    }
}
