// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A signal source with one output port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible signal name.</param>
/// <param name="Position">Position in grid units.</param>
// Wejście schematu; dziedziczy po Element.
public sealed record InputElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    // Jeden port wyjściowy z prawej.
    public override ImmutableArray<ElementPort> Ports() => [new(PortRef.Out(Id), Side.Right)];
}
