// Biblioteka: kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// An element of the sketch of a circuit: a name, a place on the grid and a rotation (quarter turns clockwise). The derived
/// classes say where the terminals are and how big the body is (polymorphism).
/// </summary>
// Element szkicu: nazwa, położenie i obrót; końcówki określają klasy pochodne.
public abstract record SketchElement(string Name, LayoutPoint Center, int Rotation)
{
    /// <summary>The terminals, in the order of the pins.</summary>
    // Końcówki w kolejności numerów.
    public abstract ImmutableArray<LayoutPoint> Terminals { get; }

    /// <summary>The body (left, top, width, height): wires must not cross it.</summary>
    // Prostokąt ciała elementu.
    public abstract (int Left, int Top, int Width, int Height) Body { get; }

    /// <summary>The element moved by the given step.</summary>
    // Element przesunięty o wektor.
    public SketchElement MovedBy(int dx, int dy) => this with { Center = new(Center.X + dx, Center.Y + dy) };

    /// <summary>The element turned a quarter clockwise.</summary>
    // Element obrócony o ćwierć obrotu w prawo.
    public SketchElement Turned() => this with { Rotation = (Rotation + 1) % 4 };

    /// <summary>True when the point lies inside the body.</summary>
    // Czy punkt leży w ciele elementu.
    public bool Covers(LayoutPoint point)
    {
        // Prostokąt.
        (int left, int top, int width, int height) = Body;
        // Punkt w środku (z brzegami).
        return point.X >= left && point.X <= left + width && point.Y >= top && point.Y <= top + height;
    }

    /// <summary>True when the open interior of the body is crossed by the straight segment.</summary>
    // Czy odcinek przechodzi przez wnętrze ciała.
    public bool IsCrossedBy(LayoutPoint from, LayoutPoint to)
    {
        // Prostokąt.
        (int left, int top, int width, int height) = Body;
        // Odcinek poziomy.
        if (from.Y == to.Y)
        {
            // Wysokość wewnątrz i zachodzenie przedziałów x.
            return from.Y > top && from.Y < top + height && Math.Max(Math.Min(from.X, to.X), left) < Math.Min(Math.Max(from.X, to.X), left + width);
        }

        // Odcinek pionowy: x wewnątrz i zachodzenie przedziałów y.
        return from.X > left && from.X < left + width && Math.Max(Math.Min(from.Y, to.Y), top) < Math.Min(Math.Max(from.Y, to.Y), top + height);
    }
}
