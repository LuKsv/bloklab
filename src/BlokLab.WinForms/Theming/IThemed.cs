// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>A control that paints itself and takes its colours from the theme; <see cref="Theme.Apply"/> calls it.</summary>
// Interfejs kontrolki z motywem (polimorfizm: każda stosuje paletę po swojemu).
public interface IThemed
{
    /// <summary>Uses <paramref name="palette"/> from now on (and repaints).</summary>
    // Stosuje motyw.
    void ApplyTheme(ThemePalette palette);
}
