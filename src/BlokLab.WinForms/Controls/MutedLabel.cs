// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>Secondary text (the colour <c>--bl-text-muted</c>), e.g. hints and headings of result cards.</summary>
// Etykieta z przygaszonym tekstem; dziedziczy po Label i realizuje IThemed.
public sealed class MutedLabel : Label, IThemed
{
    /// <inheritdoc/>
    // Motyw: przygaszony kolor.
    public void ApplyTheme(ThemePalette palette) => ForeColor = palette.TextMuted;
}
