using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A summing junction with ordered input ports and one output port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible junction name.</param>
/// <param name="Position">Position in grid units.</param>
/// <param name="Inputs">Input signs and sides in stable port-index order.</param>
/// <param name="Orientation">Direction of signal flow from the junction.</param>
public sealed record SumElement(
    string Id,
    string Name,
    GridPoint Position,
    ImmutableArray<SumInput> Inputs,
    Orientation Orientation) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    public override ImmutableArray<ElementPort> Ports()
    {
        ImmutableArray<ElementPort>.Builder ports = ImmutableArray.CreateBuilder<ElementPort>(Inputs.Length + 1);
        for (int index = 0; index < Inputs.Length; index++)
        {
            ports.Add(new ElementPort(PortRef.In(Id, index), Inputs[index].Side));
        }

        ports.Add(new ElementPort(PortRef.Out(Id), OutputSide(Orientation)));
        return ports.MoveToImmutable();
    }

    private static Side OutputSide(Orientation orientation) => orientation switch
    {
        Orientation.Right => Side.Right,
        Orientation.Left => Side.Left,
        Orientation.Up => Side.Top,
        Orientation.Down => Side.Bottom,
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };
}
