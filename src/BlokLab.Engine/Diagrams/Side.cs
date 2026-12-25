// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>The side of an element where a port sits (e.g. where a signal enters a summing junction).</summary>
// Wyliczenie: strona elementu.
public enum Side
{
    /// <summary>Left side.</summary>
    // Lewa.
    Left,

    /// <summary>Top side.</summary>
    // Górna.
    Top,

    /// <summary>Bottom side.</summary>
    // Dolna.
    Bottom,

    /// <summary>Right side.</summary>
    // Prawa.
    Right,
}
