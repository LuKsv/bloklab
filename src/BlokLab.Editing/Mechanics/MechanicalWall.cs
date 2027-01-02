// Biblioteki: punkty rysunku.
using BlokLab.Editing.Circuits;

// Przestrzeń nazw rysunku układów mechanicznych.
namespace BlokLab.Editing.Mechanics;

/// <summary>A wall or the floor: a line with hatching on the side <see cref="HatchX"/>, <see cref="HatchY"/> (−1, 0 or 1).</summary>
// Ściana albo podłoże z kreskowaniem.
public sealed record MechanicalWall(LayoutPoint Start, LayoutPoint End, int HatchX, int HatchY);
