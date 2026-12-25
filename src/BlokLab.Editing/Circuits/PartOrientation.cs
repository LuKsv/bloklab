// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The direction of a part on the drawing (ELE-010).</summary>
// Kierunek elementu na rysunku.
public enum PartOrientation
{
    /// <summary>Along the wire from left to right.</summary>
    // Poziomo.
    Horizontal,

    /// <summary>From the top down.</summary>
    // Pionowo.
    Vertical,
}
