// Biblioteka jakości rysowania.
using System.Drawing.Drawing2D;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>
/// The program mark drawn in code (D21): two blocks joined by an arrow, on a rounded square.
/// It is drawn in a 32 × 32 design space and scales to any size, so it stays sharp from 16 to 512 pixels.
/// </summary>
// Znak programu (dwa bloki i strzałka; klasa statyczna).
public static class BrandMark
{
    /// <summary>The largest size <see cref="Render"/> accepts.</summary>
    // Największy rozmiar obrazu.
    public const int MaxSize = 512;

    // Stałe: siatka rysunku i promień rogu.
    private const float Space = 32f;
    private const float Corner = 7f;

    /// <summary>Draws the mark into <paramref name="area"/> (the area is kept square, centred).</summary>
    /// <param name="g">Target; its smoothing is set to anti-aliased for the drawing.</param>
    /// <param name="area">Where the mark goes.</param>
    /// <param name="style">Light, dark or one colour.</param>
    /// <param name="mono">The colour of the one-colour mark; ignored for the other styles.</param>
    // Rysuje znak w obszarze.
    public static void Draw(Graphics g, RectangleF area, BrandStyle style, Color? mono = null)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Bok.
        float side = Math.Min(area.Width, area.Height);
        // Skala.
        float scale = side / Space;
        // Lewa.
        float left = area.X + ((area.Width - side) / 2);
        // Góra.
        float top = area.Y + ((area.Height - side) / 2);
        // Poprzednie wygładzanie.
        SmoothingMode before = g.SmoothingMode;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Kolor znaku.
        Color glyph = style == BrandStyle.Mono ? mono ?? Color.Black : Color.White;
        // Nie jednobarwny…
        if (style != BrandStyle.Mono)
        {
            // …kolor kwadratu…
            Color square = (style == BrandStyle.Dark ? Theme.Dark : Theme.Light).Accent;
            // …zaokrąglony kwadrat…
            using GraphicsPath path = RoundedRectangle.Path(new RectangleF(left, top, side, side), Corner * scale);
            // …pędzel…
            using var fill = new SolidBrush(square);
            // …wypełniamy.
            g.FillPath(fill, path);
        }

        // Pędzel znaku.
        using var brush = new SolidBrush(glyph);
        // Lewy blok.
        g.FillRectangle(brush, left + (4 * scale), top + (10 * scale), 9 * scale, 12 * scale);
        // Prawy blok.
        g.FillRectangle(brush, left + (19 * scale), top + (10 * scale), 9 * scale, 12 * scale);
        // Pióro.
        using var pen = new Pen(glyph, 2 * scale);
        // Linia strzałki.
        g.DrawLine(pen, left + (13 * scale), top + (16 * scale), left + (17.5f * scale), top + (16 * scale));
        // Grot.
        PointF[] head =
        [
            new(left + (19 * scale), top + (16 * scale)),
            new(left + (15.5f * scale), top + (13 * scale)),
            new(left + (15.5f * scale), top + (19 * scale)),
        ];
        // Wypełniamy grot.
        g.FillPolygon(brush, head);
        // Przywracamy wygładzanie.
        g.SmoothingMode = before;
    }

    /// <summary>A new transparent square bitmap with the mark; the caller disposes it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not between 8 and <see cref="MaxSize"/>.</exception>
    // Rysuje znak do obrazu.
    public static Bitmap Render(int size, BrandStyle style, Color? mono = null)
    {
        // Nie za mały.
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 8);
        // Nie za duży.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, MaxSize);
        // Obraz.
        var bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        // Grafika.
        using Graphics g = Graphics.FromImage(bitmap);
        // Przezroczyste tło.
        g.Clear(Color.Transparent);
        // Rysujemy.
        Draw(g, new RectangleF(0, 0, size, size), style, mono);
        // Obraz.
        return bitmap;
    }
}
