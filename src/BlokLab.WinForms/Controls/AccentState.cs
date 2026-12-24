// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>The states an <see cref="AccentButton"/> is drawn in.</summary>
// Wyliczenie: stan przycisku wyróżnionego.
public enum AccentState
{
    /// <summary>At rest.</summary>
    // Zwykły.
    Normal,

    /// <summary>The mouse is over it.</summary>
    // Najechany.
    Hover,

    /// <summary>Pressed.</summary>
    // Wciśnięty.
    Pressed,

    /// <summary>Disabled.</summary>
    // Wyłączony.
    Disabled,
}
