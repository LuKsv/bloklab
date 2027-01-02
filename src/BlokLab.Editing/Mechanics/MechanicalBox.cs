// Biblioteki: punkty rysunku.
using BlokLab.Editing.Circuits;

// Przestrzeń nazw rysunku układów mechanicznych.
namespace BlokLab.Editing.Mechanics;

/// <summary>A point on the drawing: a mass (a rectangle with its value) or, without a mass, a thin plate.</summary>
// Punkt na rysunku: masa albo płytka.
public sealed record MechanicalBox(string Point, string? Mass, string Label, LayoutPoint TopLeft, int Width, int Height)
{
    /// <summary>True when the point has a mass.</summary>
    // Czy punkt ma masę.
    public bool IsMass => Mass is not null;

    /// <summary>The right edge.</summary>
    // Prawa krawędź.
    public int Right => TopLeft.X + Width;

    /// <summary>The bottom edge.</summary>
    // Dolna krawędź.
    public int Bottom => TopLeft.Y + Height;

    /// <summary>True when the point lies strictly inside the box.</summary>
    // Czy punkt leży wewnątrz prostokąta.
    public bool Contains(LayoutPoint point) => point.X > TopLeft.X && point.X < Right && point.Y > TopLeft.Y && point.Y < Bottom;
}
