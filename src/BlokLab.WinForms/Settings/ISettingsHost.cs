using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Settings;

/// <summary>
/// A window whose settings the „Ustawienia” window changes: the theme and the section opened at the start are common to
/// every section; the window of block diagrams (<see cref="MainForm"/>) has more of them.
/// </summary>
public interface ISettingsHost
{
    /// <summary>The chosen theme; setting it recolours the window at once.</summary>
    ThemeMode ThemeMode { get; set; }

    /// <summary>The colours in use now.</summary>
    ThemePalette Palette { get; }

    /// <summary>The id of the section opened at the start without the choice screen, or null.</summary>
    string? AlwaysSection { get; set; }

    /// <summary>The section this window belongs to (the one „Zawsze otwieraj dział” names).</summary>
    StartSection Section { get; }

    /// <summary>Puts every setting of the window back to its default.</summary>
    void ResetSettings();
}
