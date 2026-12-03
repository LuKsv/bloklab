using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>Base type for an immutable block-diagram element.</summary>
/// <param name="Id">Stable machine identifier, unique within a diagram.</param>
/// <param name="Name">User-visible name.</param>
/// <param name="Position">Position in grid units.</param>
public abstract record Element(string Id, string Name, GridPoint Position)
{
    /// <summary>Returns the input and output ports in stable index order, with their drawing sides.</summary>
    public abstract ImmutableArray<ElementPort> Ports();
}
