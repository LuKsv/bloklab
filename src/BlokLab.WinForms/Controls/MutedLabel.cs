using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>Secondary text (the colour <c>--bl-text-muted</c>), e.g. hints and headings of result cards.</summary>
public sealed class MutedLabel : Label, IThemed
{
    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette) => ForeColor = palette.TextMuted;
}
