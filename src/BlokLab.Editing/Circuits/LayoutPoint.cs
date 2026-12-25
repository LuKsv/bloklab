// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>A point of the drawing of a circuit, in logical pixels (ELE-010).</summary>
/// <param name="X">From the left.</param>
/// <param name="Y">From the top.</param>
// Punkt rysunku obwodu (piksele logiczne).
public readonly record struct LayoutPoint(int X, int Y);
