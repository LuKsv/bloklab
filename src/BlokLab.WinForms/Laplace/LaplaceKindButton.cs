using System.ComponentModel;
using BlokLab.Engine.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Laplace;

/// <summary>
/// A button of the tool panel of the Laplace window (LDZ-003): a sign of the kind of task on top and its name below. A kind
/// without an engine yet is drawn greyed out (Windows draws a disabled flat button almost black, unreadable in the dark theme).
/// </summary>
public class LaplaceKindButton : Button, IThemed
{
    private Color _ink = Theme.Light.Text;
    private Color _muted = Theme.Light.TextMuted;

    /// <summary>The kind of task the button inserts.</summary>
    [DefaultValue(LaplaceTaskKind.Inverse)]
    public LaplaceTaskKind Kind { get; set; }

    /// <summary>The sign drawn on top of the button, e.g. „ℒ⁻¹”.</summary>
    [DefaultValue("")]
    public string Sign { get; set; } = "";

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _ink = palette.Text;
        _muted = palette.TextMuted;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        ArgumentNullException.ThrowIfNull(pevent);
        base.OnPaint(pevent);

        // Cover the text drawn by Windows and write the sign and the name.
        Rectangle inside = Rectangle.Inflate(ClientRectangle, -2, -2);
        using (var brush = new SolidBrush(BackColor))
        {
            pevent.Graphics.FillRectangle(brush, inside);
        }

        Color ink = Enabled ? _ink : _muted;
        int signHeight = inside.Height * 2 / 5;
        using var signFont = new Font("Cambria Math", 13F);
        TextRenderer.DrawText(
            pevent.Graphics,
            Sign,
            signFont,
            new Rectangle(inside.X, inside.Y, inside.Width, signHeight),
            ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            new Rectangle(inside.X, inside.Y + signHeight, inside.Width, inside.Height - signHeight),
            ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }
}
