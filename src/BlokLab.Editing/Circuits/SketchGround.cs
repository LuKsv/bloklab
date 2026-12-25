// Biblioteka: kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The ground symbol: one terminal at its place; everything connected to it is the node 0.</summary>
// Symbol masy: jedna końcówka, węzeł 0.
public sealed record SketchGround(string Name, LayoutPoint Center) : SketchElement(Name, Center, 0)
{
    /// <summary>The size of the symbol.</summary>
    // Rozmiar symbolu.
    public const int Size = 20;

    /// <inheritdoc/>
    // Jedna końcówka w punkcie symbolu.
    public override ImmutableArray<LayoutPoint> Terminals => [Center];

    /// <inheritdoc/>
    // Kreski masy pod punktem.
    public override (int Left, int Top, int Width, int Height) Body => (Center.X - (Size / 2), Center.Y + 4, Size, Size - 4);
}
