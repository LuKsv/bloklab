// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A summing junction with ordered input ports and one output port.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible junction name.</param>
/// <param name="Position">Position in grid units.</param>
/// <param name="Inputs">Input signs and sides in stable port-index order.</param>
/// <param name="Orientation">Direction of signal flow from the junction.</param>
// Sumator z listą wejść (znak i strona); dziedziczy po Element.
public sealed record SumElement(
    string Id,
    string Name,
    GridPoint Position,
    ImmutableArray<SumInput> Inputs,
    Orientation Orientation) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    // Porty sumatora: wszystkie wejścia i jedno wyjście.
    public override ImmutableArray<ElementPort> Ports()
    {
        // Lista o znanej długości.
        ImmutableArray<ElementPort>.Builder ports = ImmutableArray.CreateBuilder<ElementPort>(Inputs.Length + 1);
        // Dla każdego wejścia…
        for (int index = 0; index < Inputs.Length; index++)
        {
            // …port wejściowy po jego stronie.
            ports.Add(new ElementPort(PortRef.In(Id, index), Inputs[index].Side));
        }

        // Port wyjściowy.
        ports.Add(new ElementPort(PortRef.Out(Id), OutputSide(Orientation)));
        // Lista niezmienna.
        return ports.MoveToImmutable();
    }

    // Strona wyjścia zależy od obrotu.
    private static Side OutputSide(Orientation orientation) => orientation switch
    {
        // W prawo: wyjście z prawej.
        Orientation.Right => Side.Right,
        // W lewo: wyjście z lewej.
        Orientation.Left => Side.Left,
        // W górę: wyjście u góry.
        Orientation.Up => Side.Top,
        // W dół: wyjście na dole.
        Orientation.Down => Side.Bottom,
        // Nieznany obrót: błąd programu.
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };
}
