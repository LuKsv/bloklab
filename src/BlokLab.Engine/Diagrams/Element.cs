// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Base type for an immutable block-diagram element.</summary>
/// <param name="Id">Stable machine identifier, unique within a diagram.</param>
/// <param name="Name">User-visible name.</param>
/// <param name="Position">Position in grid units.</param>
// Element schematu: klasa bazowa (abstrakcyjna) dla bloku, sumatora, rozgałęzienia, wejścia i wyjścia.
public abstract record Element(string Id, string Name, GridPoint Position)
{
    /// <summary>Returns the input and output ports in stable index order, with their drawing sides.</summary>
    // Porty elementu; każdy rodzaj elementu podaje swoje (polimorfizm).
    public abstract ImmutableArray<ElementPort> Ports();
}
