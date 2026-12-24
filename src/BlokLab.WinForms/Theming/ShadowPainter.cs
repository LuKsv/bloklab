// Biblioteka jakości rysowania.
using System.Drawing.Drawing2D;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>
/// A soft shadow under a rounded shape, made of a few translucent outlines that fade outwards. A shadow is drawn once into a
/// small bitmap and then only copied (UX-046): drawing the outlines on every repaint was the slowest part of a card.
/// </summary>
// Rysuje miękkie cienie (z pamięcią gotowych obrazów; klasa statyczna).
public static class ShadowPainter
{
    // Najwięcej obrazów w pamięci.
    private const int CacheLimit = 48;

    // Pamięć obrazów cieni.
    private static readonly Dictionary<(int Width, int Height, int Radius, int Argb, int Offset, int Blur), Bitmap> Cache = [];
    // Blokada pamięci.
    private static readonly Lock CacheLock = new();

    /// <summary>How far the shadow reaches beyond the shape, in pixels: the blur and the offset down.</summary>
    // Zasięg cienia.
    public static int Reach(int offset, int blur) => blur + offset;

    /// <summary>Paints the shadow of <paramref name="shape"/> (the shadow stays within <see cref="Reach"/> pixels of it).</summary>
    /// <param name="g">Target.</param>
    /// <param name="shape">The shape that casts the shadow.</param>
    /// <param name="radius">Corner radius of the shape in pixels.</param>
    /// <param name="color">Shadow colour; its alpha is the strength next to the shape.</param>
    /// <param name="offset">How far the shadow is moved down.</param>
    /// <param name="blur">How far it fades out.</param>
    // Rysuje cień kształtu.
    public static void Paint(Graphics g, Rectangle shape, float radius, Color color, int offset, int blur)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Bez cienia…
        if (blur <= 0 || color.A == 0)
        {
            // …koniec.
            return;
        }

        // Margines.
        int margin = blur + Math.Abs(offset) + 1;
        // Klucz pamięci.
        (int, int, int, int, int, int) key = (shape.Width, shape.Height, (int)Math.Round(radius * 4), color.ToArgb(), offset, blur);
        // Obraz.
        Bitmap bitmap;
        // Pod blokadą…
        lock (CacheLock)
        {
            // …brak w pamięci…
            if (!Cache.TryGetValue(key, out bitmap!))
            {
                // …pełna pamięć…
                if (Cache.Count >= CacheLimit)
                {
                    Cache.Clear(); // the evicted bitmaps are left to the garbage collector: one may still be in use
                }

                // …nowy obraz…
                bitmap = new Bitmap(shape.Width + (2 * margin), shape.Height + (2 * margin), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                // …grafika…
                using Graphics target = Graphics.FromImage(bitmap);
                // …rysujemy…
                Draw(target, new Rectangle(margin, margin, shape.Width, shape.Height), radius, color, offset, blur);
                // …zapamiętujemy.
                Cache[key] = bitmap;
            }
        }

        // Rysujemy obraz.
        g.DrawImageUnscaled(bitmap, shape.X - margin, shape.Y - margin);
    }

    // Rysuje cień warstwami.
    private static void Draw(Graphics g, Rectangle shape, float radius, Color color, int offset, int blur)
    {
        // Poprzednie wygładzanie.
        SmoothingMode before = g.SmoothingMode;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Dla każdej warstwy…
        for (int layer = blur; layer >= 1; layer--)
        {
            // The outer layers are the faintest; the layers add up towards the shape.
            double fade = 1.0 - ((layer - 1) / (double)blur);
            // …przezroczystość…
            int alpha = (int)Math.Round(color.A * fade * fade / blur * 2);
            // …niewidoczna…
            if (alpha <= 0)
            {
                // …pomijamy…
                continue;
            }

            // …obszar…
            var box = new RectangleF(shape.X - layer, shape.Y - layer + offset, shape.Width + (2 * layer), shape.Height + (2 * layer));
            // …ścieżka…
            using GraphicsPath path = RoundedRectangle.Path(box, radius + layer);
            // …pędzel…
            using var brush = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), color.R, color.G, color.B));
            // …wypełniamy.
            g.FillPath(brush, path);
        }

        // Przywracamy.
        g.SmoothingMode = before;
    }
}
