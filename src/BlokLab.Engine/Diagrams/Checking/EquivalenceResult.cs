using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Result of comparing two diagrams by their transfer functions.</summary>
/// <param name="Pairs">Every input → output pair whose input and output names exist in both diagrams.</param>
/// <param name="OnlyInFirst">Names of inputs and outputs that exist only in the first diagram (information only).</param>
/// <param name="OnlyInSecond">Names of inputs and outputs that exist only in the second diagram (information only).</param>
public sealed record EquivalenceResult(
    ImmutableArray<PairComparison> Pairs,
    ImmutableArray<string> OnlyInFirst,
    ImmutableArray<string> OnlyInSecond)
{
    /// <summary>True when there is at least one common pair and all common pairs have the same transfer.</summary>
    public bool IsEquivalent => !Pairs.IsEmpty && Pairs.All(pair => pair.IsEquivalent);

    /// <summary>The common pairs whose transfers differ.</summary>
    public ImmutableArray<PairComparison> Differences => [.. Pairs.Where(pair => !pair.IsEquivalent)];
}
