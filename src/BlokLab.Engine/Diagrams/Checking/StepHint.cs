using BlokLab.Engine.Diagrams.Reduction;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The next step of the solution for the diagram as it is now, used for graded hints (docs/UX.md §5).</summary>
public static class StepHint
{
    private static readonly string[] Preparation = ["superposition", "output-selection", "mason-fallback"];

    /// <summary>
    /// The first transformation step the program would make: the diagram of the step, its rule and its elements (all as in
    /// <see cref="ReductionStep"/>). Null when nothing is left to do, or when the program has no classical step to offer.
    /// </summary>
    /// <param name="diagram">The diagram the student is looking at.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <exception cref="DiagramException">The diagram is invalid.</exception>
    public static ReductionStep? Next(Diagram diagram, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ReductionResult result = ReductionEngine.Solve(diagram, input, output, new ReductionOptions { MasonFallback = false });
        return result.Steps.FirstOrDefault(step => !Preparation.Contains(step.RuleId, StringComparer.Ordinal));
    }
}
