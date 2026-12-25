// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A transfer-function block with one input and one output.</summary>
/// <param name="Id">Stable machine identifier.</param>
/// <param name="Name">User-visible block name.</param>
/// <param name="Position">Position in grid units.</param>
/// <param name="Value">Optional expression for the block value.</param>
/// <param name="Orientation">Direction of signal flow through the block.</param>
/// <param name="Size">How big the block is drawn.</param>
// Blok z transmitancją; rekord niezmienny, dziedziczy po Element.
public sealed record BlockElement(
    string Id,
    string Name,
    GridPoint Position,
    string? Value,
    Orientation Orientation,
    BlockSize Size = BlockSize.Normal) : Element(Id, Name, Position)
{
    /// <inheritdoc />
    // Porty bloku (nadpisanie metody abstrakcyjnej): wejście i wyjście.
    public override ImmutableArray<ElementPort> Ports() =>
    [
        new(PortRef.In(Id), InputSide(Orientation)),
        new(PortRef.Out(Id), OutputSide(Orientation)),
    ];

    // Strona wejścia zależy od obrotu bloku.
    private static Side InputSide(Orientation orientation) => orientation switch
    {
        // W prawo: wejście z lewej.
        Orientation.Right => Side.Left,
        // W lewo: wejście z prawej.
        Orientation.Left => Side.Right,
        // W górę: wejście od dołu.
        Orientation.Up => Side.Bottom,
        // W dół: wejście od góry.
        Orientation.Down => Side.Top,
        // Nieznany obrót: błąd programu.
        _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "Unknown orientation."),
    };

    // Strona wyjścia zależy od obrotu bloku.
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
