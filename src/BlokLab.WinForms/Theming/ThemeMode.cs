// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>The colour theme chosen in the View menu (docs/UX.md §9.4); the same choices as the switch on the website.</summary>
// Wyliczenie: tryb motywu.
public enum ThemeMode
{
    /// <summary>Follow the Windows setting (apps light or dark).</summary>
    // Jak system.
    System,

    /// <summary>Always light.</summary>
    // Jasny.
    Light,

    /// <summary>Always dark.</summary>
    // Ciemny.
    Dark,
}
