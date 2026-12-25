// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>What the user chose in the „Coś poszło nie tak” window.</summary>
// Wyliczenie: wybór po błędzie.
public enum ErrorChoice
{
    /// <summary>Go on working (the window of the program stays open).</summary>
    // Pracuj dalej.
    Continue,

    /// <summary>Close the program.</summary>
    // Zakończ.
    Exit,
}
