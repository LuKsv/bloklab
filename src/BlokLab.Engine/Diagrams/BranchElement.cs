// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A signal pickoff with one input and one branching output.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible branch name.</param>
/// <param name="Position">Position in grid units.</param>
// Punkt rozgałęzienia; dziedziczy po Element.
public sealed record BranchElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    // Porty: wejście z lewej, wyjście z prawej.
    public override ImmutableArray<ElementPort> Ports() =>
    [
        new(PortRef.In(Id), Side.Left),
        new(PortRef.Out(Id), Side.Right),
    ];
}
