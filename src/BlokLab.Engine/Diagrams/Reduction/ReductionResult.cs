using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>The outcome of a reduction: every step, the last state and, when it ended in one block, the transfer function.</summary>
/// <param name="Steps">Steps in order.</param>
/// <param name="Final">State after the last step.</param>
/// <param name="IsComplete">True when only one block between the input and the output is left.</param>
/// <param name="Transfer">The transfer function in atoms of the original blocks; null while incomplete or when singular.</param>
public sealed record ReductionResult(
    ImmutableArray<ReductionStep> Steps,
    ReductionState Final,
    bool IsComplete,
    RationalFunction? Transfer)
{
    /// <summary>True when the search of moves stopped at its limit of states or time.</summary>
    public bool LimitExceeded { get; init; }
}
