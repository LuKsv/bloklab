using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Theming;

/// <summary>A soft shadow under a rounded shape, made of a few translucent outlines that fade outwards.</summary>
public static class ShadowPainter
{
    /// <summary>How far the shadow reaches beyond the shape, in pixels: the blur and the offset down.</summary>
    public static int Reach(int offset, int blur) => blur + offset;

    /// <summary>Paints the shadow of <paramref name="shape"/> (the shadow stays within <see cref="Reach"/> pixels of it).</summary>
    /// <param name="g">Target.</param>
    /// <param name="shape">The shape that casts the shadow.</param>
    /// <param name="radius">Corner radius of the shape in pixels.</param>
    /// <param name="color">Shadow colour; its alpha is the strength next to the shape.</param>
    /// <param name="offset">How far the shadow is moved down.</param>
    /// <param name="blur">How far it fades out.</param>
    public static void Paint(Graphics g, Rectangle shape, float radius, Color color, int offset, int blur)
    {
        ArgumentNullException.ThrowIfNull(g);
        if (blur <= 0 || color.A == 0)
        {
            return;
        }

        SmoothingMode before = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int layer = blur; layer >= 1; layer--)
        {
            // The outer layers are the faintest; the layers add up towards the shape.
            double fade = 1.0 - ((layer - 1) / (double)blur);
            int alpha = (int)Math.Round(color.A * fade * fade / blur * 2);
            if (alpha <= 0)
            {
                continue;
            }

            var box = new RectangleF(shape.X - layer, shape.Y - layer + offset, shape.Width + (2 * layer), shape.Height + (2 * layer));
            using GraphicsPath path = RoundedRectangle.Path(box, radius + layer);
            using var brush = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), color.R, color.G, color.B));
            g.FillPath(brush, path);
        }

        g.SmoothingMode = before;
    }
}
