using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A signal source with one output port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible signal name.</param>
/// <param name="Position">Position in grid units.</param>
public sealed record InputElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    public override ImmutableArray<ElementPort> Ports() => [new(PortRef.Out(Id), Side.Right)];
}
