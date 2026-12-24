// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A large button of the start screen. Windows draws the text of a disabled flat button almost black, which cannot be
/// read in the dark theme, so a disabled tile draws its text in the muted colour of the theme.
/// </summary>
// Przycisk-kafelek z czytelnym tekstem po wyłączeniu; dziedziczy po Button i realizuje IThemed.
public class TileButton : Button, IThemed
{
    // Kolor tekstu wyłączonego.
    private Color _disabledText = Theme.Light.TextMuted;

    /// <summary>The colour of the text while the tile is disabled.</summary>
    // Atrybut: projektant tego nie pokazuje.
    [System.ComponentModel.Browsable(false)]
    public Color DisabledTextColor => _disabledText;

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor tekstu wyłączonego.
        _disabledText = palette.TextMuted;
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs pevent)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(pevent);
        // Windows rysuje przycisk.
        base.OnPaint(pevent);
        // Włączony…
        if (Enabled)
        {
            // …koniec.
            return;
        }

        // Cover the text drawn by Windows (inside the border) and write it again.
        Rectangle inside = Rectangle.Inflate(ClientRectangle, -2, -2);
        // Pędzel tła…
        using (var brush = new SolidBrush(BackColor))
        {
            // …zamalowujemy tekst.
            pevent.Graphics.FillRectangle(brush, inside);
        }

        // Tekst na nowo.
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            inside,
            _disabledText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }
}
