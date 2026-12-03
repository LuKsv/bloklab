namespace BlokLab.WinForms.Theming;

/// <summary>A control that paints itself and takes its colours from the theme; <see cref="Theme.Apply"/> calls it.</summary>
public interface IThemed
{
    /// <summary>Uses <paramref name="palette"/> from now on (and repaints).</summary>
    void ApplyTheme(ThemePalette palette);
}
