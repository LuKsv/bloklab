using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Settings of <see cref="ReductionEngine"/>.</summary>
public sealed record ReductionOptions
{
    /// <summary>Rules in order of priority; the simple rules when null.</summary>
    public ImmutableArray<IReductionRule>? Rules { get; init; }

    /// <summary>
    /// Compare transfer functions exactly after every step (tests, Debug builds); otherwise a quick test at random
    /// points is used (Schwartz–Zippel, docs/MATH.md §9).
    /// </summary>
    public bool ExactCheck { get; init; } =
#if DEBUG
        true;
#else
        false;
#endif

    /// <summary>Seed of the random points of the quick test.</summary>
    public int Seed { get; init; } = 20260101;
}
