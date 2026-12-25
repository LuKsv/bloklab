// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A point on the drawing grid, in grid units (x to the right, y downwards).</summary>
/// <param name="X">Column.</param>
/// <param name="Y">Row.</param>
// Punkt siatki (współrzędne całkowite).
public readonly record struct GridPoint(int X, int Y);
