// Przestrzeń nazw okna działu mechanicznego.
namespace BlokLab.WinForms.Mechanical;

/// <summary>What the window of a part asks for (MEC-013).</summary>
// Rodzaj okna elementu.
public enum MechanicalPartKind
{
    /// <summary>A new mass at a point.</summary>
    // Nowa masa.
    Mass,

    /// <summary>A new spring between two points.</summary>
    // Nowa sprężyna.
    Spring,

    /// <summary>A new damper between two points.</summary>
    // Nowy tłumik.
    Damper,

    /// <summary>The input of the system.</summary>
    // Wejście.
    Input,

    /// <summary>The output of the system.</summary>
    // Wyjście.
    Output,

    /// <summary>A new value of an existing part.</summary>
    // Nowa wartość elementu.
    Value,
}
