using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A transfer-function block with one input and one output.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible block name.</param>
/// <param name="Position">Position in grid units.</param>
/// <param name="Value">Optional expression for the block value.</param>
/// <param name="Orientation">Direction of signal flow through the block.</param>
/// <param name="Size">How big the block is drawn.</param>
public sealed record BlockElement(
    string Id,
    string Name,
    GridPoint Position,
    string? Value,
    Orientation Orientation,
    BlockSize Size = BlockSize.Normal) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    public override ImmutableArray<ElementPort> Ports() =>
    [
        new(PortRef.In(Id), InputSide(Orientation)),
        new(PortRef.Out(Id), OutputSide(Orientation)),
    ];

    private static Side InputSide(Orientation orientation) => orientation switch
    {
        Orientation.Right => Side.Left,
        Orientation.Left => Side.Right,
        Orientation.Up => Side.Bottom,
        Orientation.Down => Side.Top,
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };

    private static Side OutputSide(Orientation orientation) => orientation switch
    {
        Orientation.Right => Side.Right,
        Orientation.Left => Side.Left,
        Orientation.Up => Side.Top,
        Orientation.Down => Side.Bottom,
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };
}
