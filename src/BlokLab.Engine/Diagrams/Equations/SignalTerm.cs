// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>One signed signal term, with the block chain leading to its source.</summary>
/// <param name="SourceName">Input, summed signal, output signal, or wire label.</param>
/// <param name="SourceElementId">Diagram element that provides the named signal, if any.</param>
/// <param name="Gain">Product of block atoms between the source and the equation input.</param>
/// <param name="Sign">Sign from the summing-junction input.</param>
/// <param name="WireIds">Diagram wires traversed from the source toward this term.</param>
// Składnik równania: sygnał źródła, element, wzmocnienie, znak, przewody.
public sealed record SignalTerm(
    string SourceName,
    string? SourceElementId,
    Monomial Gain,
    Sign Sign,
    ImmutableArray<string> WireIds);
