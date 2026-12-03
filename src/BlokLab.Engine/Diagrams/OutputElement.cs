using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A signal sink with one input port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible signal name.</param>
/// <param name="Position">Position in grid units.</param>
public sealed record OutputElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    public override ImmutableArray<ElementPort> Ports() => [new(PortRef.In(Id), Side.Left)];
}
