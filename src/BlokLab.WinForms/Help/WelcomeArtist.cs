using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Help;

/// <summary>Draws the pictures of the welcome slides in one colour (a line drawing).</summary>
public static class WelcomeArtist
{
    /// <summary>Draws <paramref name="art"/> inside <paramref name="area"/> in <paramref name="color"/>.</summary>
    public static void Draw(Graphics g, RectangleF area, WelcomeArt art, Color color)
    {
        ArgumentNullException.ThrowIfNull(g);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float unit = Math.Min(area.Width, area.Height);
        float line = Math.Max(2F, unit / 40F);
        using var pen = new Pen(color, line) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round };
        switch (art)
        {
            case WelcomeArt.Mark:
                BrandMark.Draw(g, new RectangleF(area.X + ((area.Width - unit) / 2), area.Y, unit, unit), BrandStyle.Mono, color);
                break;
            case WelcomeArt.Blocks:
                DrawBlocks(g, area, pen);
                break;
            default:
                DrawPage(g, area, pen);
                break;
        }
    }

    private static void DrawBlocks(Graphics g, RectangleF area, Pen pen)
    {
        float w = area.Width / 5F;
        float h = Math.Min(area.Height * 0.4F, w * 0.8F);
        float y = area.Y + ((area.Height - h) / 2);
        for (int i = 0; i < 3; i++)
        {
            float x = area.X + (w * 0.4F) + (i * w * 1.6F);
            g.DrawRectangle(pen, x, y, w, h);
            if (i < 2)
            {
                float from = x + w;
                float to = x + (w * 1.6F);
                g.DrawLine(pen, from, y + (h / 2), to, y + (h / 2));
                g.DrawLine(pen, to - (w * 0.12F), y + (h / 2) - (w * 0.1F), to, y + (h / 2));
                g.DrawLine(pen, to - (w * 0.12F), y + (h / 2) + (w * 0.1F), to, y + (h / 2));
            }
        }
    }

    private static void DrawPage(Graphics g, RectangleF area, Pen pen)
    {
        float h = area.Height;
        float w = h * 0.72F;
        float x = area.X + ((area.Width - w) / 2);
        float fold = w * 0.28F;
        PointF[] outline = [new(x, area.Y), new(x + w - fold, area.Y), new(x + w, area.Y + fold), new(x + w, area.Y + h), new(x, area.Y + h)];
        g.DrawPolygon(pen, outline);
        g.DrawLines(pen, [new PointF(x + w - fold, area.Y), new PointF(x + w - fold, area.Y + fold), new PointF(x + w, area.Y + fold)]);
        for (int i = 0; i < 4; i++)
        {
            float lineY = area.Y + (h * (0.45F + (i * 0.12F)));
            g.DrawLine(pen, x + (w * 0.18F), lineY, x + (w * (i == 3 ? 0.55F : 0.82F)), lineY);
        }
    }
}
