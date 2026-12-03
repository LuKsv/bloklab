using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Theming;

/// <summary>Rounded rectangles for cards, fields and chips (corner radius <see cref="Theme.Radius"/> on the website).</summary>
internal static class RoundedRectangle
{
    /// <summary>The outline of <paramref name="bounds"/> with corners of <paramref name="radius"/> pixels.</summary>
    public static GraphicsPath Path(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(2 * radius, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Fills a rounded rectangle and draws its border inside it (anti-aliased).</summary>
    public static void Paint(Graphics g, Rectangle bounds, float radius, Color fill, Color border, float borderWidth)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF inner = new(bounds.X + (borderWidth / 2), bounds.Y + (borderWidth / 2), bounds.Width - borderWidth - 1, bounds.Height - borderWidth - 1);
        using GraphicsPath path = Path(inner, radius);
        using (var brush = new SolidBrush(fill))
        {
            g.FillPath(brush, path);
        }

        if (borderWidth > 0)
        {
            using var pen = new Pen(border, borderWidth);
            g.DrawPath(pen, path);
        }
    }

    /// <summary>A wavy line from <paramref name="left"/> to <paramref name="right"/> at <paramref name="y"/>, like a spelling mark.</summary>
    public static void Wave(Graphics g, Color color, float left, float right, float y, float amplitude, float width)
    {
        if (right <= left)
        {
            return;
        }

        float step = Math.Max(2F, amplitude * 2);
        var points = new List<PointF>();
        for (float x = left, i = 0; x <= right + 0.01F; x += step, i++)
        {
            points.Add(new PointF(Math.Min(x, right), y + (i % 2 == 0 ? 0 : amplitude)));
        }

        if (points.Count < 2)
        {
            points.Add(new PointF(right, y + amplitude));
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, width) { LineJoin = LineJoin.Round };
        g.DrawLines(pen, [.. points]);
    }
}
