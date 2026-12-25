// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw rysunku obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>A wire of the drawing: a straight segment, horizontal or vertical (ELE-010).</summary>
/// <param name="From">The first end.</param>
/// <param name="To">The second end.</param>
/// <param name="Node">The node of the circuit the wire belongs to.</param>
// Przewód: odcinek poziomy albo pionowy w węźle obwodu.
public sealed record CircuitWire(LayoutPoint From, LayoutPoint To, int Node)
{
    /// <summary>True for a horizontal segment.</summary>
    // Czy poziomy.
    public bool IsHorizontal => From.Y == To.Y;

    /// <summary>The ends.</summary>
    // Końce.
    public ImmutableArray<LayoutPoint> Ends => [From, To];
}
