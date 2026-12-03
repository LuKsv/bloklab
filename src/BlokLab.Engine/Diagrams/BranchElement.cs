using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A signal pickoff with one input and one branching output.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible branch name.</param>
/// <param name="Position">Position in grid units.</param>
public sealed record BranchElement(string Id, string Name, GridPoint Position) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    public override ImmutableArray<ElementPort> Ports() =>
    [
        new(PortRef.In(Id), Side.Left),
        new(PortRef.Out(Id), Side.Right),
    ];
}
