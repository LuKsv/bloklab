// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Result of comparing two diagrams by their transfer functions.</summary>
/// <param name="Pairs">Every input → output pair whose input and output names exist in both diagrams.</param>
/// <param name="OnlyInFirst">Names of inputs and outputs that exist only in the first diagram (information only).</param>
/// <param name="OnlyInSecond">Names of inputs and outputs that exist only in the second diagram (information only).</param>
// Wynik porównania schematów: pary, nazwy tylko w pierwszym i tylko w drugim.
public sealed record EquivalenceResult(
    ImmutableArray<PairComparison> Pairs,
    ImmutableArray<string> OnlyInFirst,
    ImmutableArray<string> OnlyInSecond)
{
    /// <summary>True when there is at least one common pair and all common pairs have the same transfer.</summary>
    // Czy równoważne (wszystkie pary równe).
    public bool IsEquivalent => !Pairs.IsEmpty && Pairs.All(pair => pair.IsEquivalent);

    /// <summary>The common pairs whose transfers differ.</summary>
    // Pary różne.
    public ImmutableArray<PairComparison> Differences => [.. Pairs.Where(pair => !pair.IsEquivalent)];
}
