// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A diagram reduced to one input or one output, with a description of what was taken away (for a solution step).</summary>
/// <param name="Diagram">The reduced diagram.</param>
/// <param name="RemovedElements">Elements removed from the original, in its order (pickoff nodes that only had to be merged away are not listed).</param>
/// <param name="RemovedSumInputs">Inputs taken off summing junctions that stayed in the diagram.</param>
/// <param name="UnconnectedOutputs">Names of outputs that stayed but no longer receive any signal (their transfer is 0).</param>
// Wynik odchudzenia schematu: nowy schemat i co usunięto.
public sealed record DiagramReduction(
    Diagram Diagram,
    ImmutableArray<Element> RemovedElements,
    ImmutableArray<SumInputRemoval> RemovedSumInputs,
    ImmutableArray<string> UnconnectedOutputs)
{
    /// <summary>Names of the removed inputs, such as <c>Z</c> for „Przyjmujemy Z = 0”.</summary>
    // Nazwy usuniętych wejść.
    public ImmutableArray<string> RemovedInputNames => [.. RemovedElements.OfType<InputElement>().Select(input => input.Name)];

    /// <summary>Whether nothing was removed.</summary>
    // Czy nic nie usunięto.
    public bool IsUnchanged => RemovedElements.IsEmpty && RemovedSumInputs.IsEmpty;
}

/// <summary>An input taken off a summing junction.</summary>
/// <param name="SumName">Name of the summing junction.</param>
/// <param name="InputNumber">Position of the input in the original junction, counted from 1.</param>
/// <param name="Sign">Sign of the removed input.</param>
/// <param name="SourceName">Name of the element whose signal came in there (for example the input <c>Z</c>), or null.</param>
// Usunięte wejście sumatora: sumator, numer, znak, źródło.
public sealed record SumInputRemoval(string SumName, int InputNumber, Sign Sign, string? SourceName);
