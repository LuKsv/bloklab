// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A signal sink with one input port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible signal name.</param>
/// <param name="Position">Position in grid units.</param>
// Wyjście schematu; dziedziczy po Element.
public sealed record OutputElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    // Jeden port wejściowy z lewej.
    public override ImmutableArray<ElementPort> Ports() => [new(PortRef.In(Id), Side.Left)];
}
