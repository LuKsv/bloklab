using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A large button of the start screen. Windows draws the text of a disabled flat button almost black, which cannot be
/// read in the dark theme, so a disabled tile draws its text in the muted colour of the theme.
/// </summary>
public class TileButton : Button, IThemed
{
    private Color _disabledText = Theme.Light.TextMuted;

    /// <summary>The colour of the text while the tile is disabled.</summary>
    [System.ComponentModel.Browsable(false)]
    public Color DisabledTextColor => _disabledText;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _disabledText = palette.TextMuted;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        ArgumentNullException.ThrowIfNull(pevent);
        base.OnPaint(pevent);
        if (Enabled)
        {
            return;
        }

        // Cover the text drawn by Windows (inside the border) and write it again.
        Rectangle inside = Rectangle.Inflate(ClientRectangle, -2, -2);
        using (var brush = new SolidBrush(BackColor))
        {
            pevent.Graphics.FillRectangle(brush, inside);
        }

        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            inside,
            _disabledText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}
