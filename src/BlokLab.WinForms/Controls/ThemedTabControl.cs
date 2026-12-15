using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A tab control painted from the palette (UX-028): the system draws the strip of the tab headers and the frame white, which
/// is a light island in the dark theme. The pages are ordinary child controls and keep drawing themselves.
/// </summary>
public class ThemedTabControl : TabControl, IThemed
{
    private ThemePalette _palette = Theme.Light;

    /// <summary>A tab control in the light palette until the theme is applied.</summary>
    public ThemedTabControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(_palette.Bg);
        if (TabCount > 0)
        {
            Rectangle page = TabPages[0].Bounds;
            using var border = new Pen(_palette.Border);
            g.DrawRectangle(border, Rectangle.Inflate(page, 1, 1));
        }

        for (int i = 0; i < TabCount; i++)
        {
            Rectangle bounds = GetTabRect(i);
            bool selected = i == SelectedIndex;
            using (var brush = new SolidBrush(selected ? _palette.Surface : _palette.Bg))
            {
                g.FillRectangle(brush, bounds);
            }

            using (var pen = new Pen(_palette.Border))
            {
                g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height);
            }

            TextRenderer.DrawText(g, TabPages[i].Text, Font, bounds, selected ? _palette.Text : _palette.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (selected)
            {
                using var accent = new Pen(_palette.Accent, 2);
                g.DrawLine(accent, bounds.Left + 1, bounds.Top + 1, bounds.Right - 2, bounds.Top + 1);
            }
        }
    }
}
