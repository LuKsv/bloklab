// Przestrzenie nazw ekranu startowego i motywów.
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>
/// A window whose settings the „Ustawienia” window changes: the theme and the section opened at the start are common to
/// every section; the window of block diagrams (<see cref="MainForm"/>) has more of them.
/// </summary>
// Interfejs okna z ustawieniami (realizują go okna działów).
public interface ISettingsHost
{
    /// <summary>The chosen theme; setting it recolours the window at once.</summary>
    // Tryb motywu.
    ThemeMode ThemeMode { get; set; }

    /// <summary>The colours in use now.</summary>
    // Paleta.
    ThemePalette Palette { get; }

    /// <summary>The id of the section opened at the start without the choice screen, or null.</summary>
    // Stały dział na starcie (albo null).
    string? AlwaysSection { get; set; }

    /// <summary>The section this window belongs to (the one „Zawsze otwieraj dział” names).</summary>
    // Dział okna.
    StartSection Section { get; }

    /// <summary>Puts every setting of the window back to its default.</summary>
    // Przywraca ustawienia domyślne.
    void ResetSettings();
}
