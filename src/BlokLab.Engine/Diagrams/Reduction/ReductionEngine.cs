using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// The greedy driver of the simple reductions (docs/MATH.md §8, point 3): tidying, then, in this order of priority,
/// series connection, parallel connection, merging of junctions and feedback, always taking the first match in a fixed
/// order (along the diagram from its beginning), until one block is left or nothing fits.
/// </summary>
public static class ReductionEngine
{
    /// <summary>The simple rules in order of priority.</summary>
    public static ImmutableArray<IReductionRule> SimpleRules { get; } = [new SeriesRule(), new ParallelRule(), new SumMergeRule(), new FeedbackRule()];

    /// <summary>Reduces the diagram with the simple rules.</summary>
    /// <param name="diagram">Diagram with one input and one output to reduce.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    public static ReductionResult Solve(Diagram diagram, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ReductionState state = ReductionState.Start(diagram);
        List<ReductionStep> steps = [];
        CleanupResult first = ReductionCleanup.Run(state);
        if (first.Actions.Length > 0)
        {
            steps.Add(CleanupStep(state, first));
            state = first.State;
        }

        int limit = 8 + (4 * diagram.Elements.Length);
        for (int round = 0; round < limit; round++)
        {
            ReductionStep? step = NextStep(state);
            if (step is null)
            {
                break;
            }

            steps.Add(step);
            state = step.After;
        }

        bool complete = IsOneBlock(state.Diagram);
        return new ReductionResult([.. steps], state, complete, complete ? state.TransferFunction(input, output) : null);
    }

    private static ReductionStep? NextStep(ReductionState state)
    {
        foreach (IReductionRule rule in SimpleRules)
        {
            RuleMatch? match = rule.FindMatches(state).FirstOrDefault();
            if (match is not null)
            {
                return rule.Apply(state, match);
            }
        }

        return null;
    }

    private static bool IsOneBlock(Diagram diagram) =>
        diagram.Elements.Length == 3
        && diagram.Elements.OfType<InputElement>().Count() == 1
        && diagram.Elements.OfType<OutputElement>().Count() == 1
        && diagram.Elements.OfType<BlockElement>().Count() == 1
        && diagram.Wires.Length == 2;

    private static ReductionStep CleanupStep(ReductionState before, CleanupResult cleanup)
    {
        RichTextBuilder description = new();
        for (int index = 0; index < cleanup.Actions.Length; index++)
        {
            description.AddText(index == 0 ? cleanup.Actions[index].Description : " " + cleanup.Actions[index].Description);
        }

        return new ReductionStep(
            "cleanup",
            "Porządkowanie schematu",
            [.. cleanup.Removed, .. cleanup.Changed],
            before,
            cleanup.State,
            [],
            description.Build(),
            new SolutionStep.ElementHighlights(cleanup.Added, cleanup.Removed, cleanup.Changed));
    }
}
