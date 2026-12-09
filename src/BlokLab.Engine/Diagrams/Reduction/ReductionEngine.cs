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
    /// <summary>The rules that move branches and junction inputs (docs/MATH.md §3.1–§3.5), in the fixed order of the search.</summary>
    public static ImmutableArray<IReductionRule> MoveRules { get; } =
        [new BranchBeforeBlockRule(), new SumInputBehindBlockRule(), new BranchAfterBlockRule(), new SumInputBeforeBlockRule(), new SumSwapRule()];

    /// <summary>The simple rules in order of priority.</summary>
    public static ImmutableArray<IReductionRule> SimpleRules { get; } = [new SeriesRule(), new ParallelRule(), new SumMergeRule(), new FeedbackRule()];

    /// <summary>Reduces the diagram with the simple rules.</summary>
    /// <param name="diagram">Diagram with one input and one output to reduce.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <param name="options">Rules and the kind of check; defaults when null.</param>
    /// <exception cref="ReductionCheckException">A step changed the transfer function (a bug in the rule).</exception>
    public static ReductionResult Solve(Diagram diagram, string input, string output, ReductionOptions? options = null)
    {
        options ??= new ReductionOptions();
        ImmutableArray<IReductionRule> rules = options.Rules ?? SimpleRules;
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        (ReductionState state, List<ReductionStep> steps) = ReductionPreparation.Prepare(diagram, input, output);
        foreach (ReductionStep preparation in steps)
        {
            Verify(preparation, input, output, options);
        }

        CleanupResult first = ReductionCleanup.Run(state);
        if (first.Actions.Length > 0)
        {
            ReductionStep cleanup = CleanupStep(state, first);
            Verify(cleanup, input, output, options);
            steps.Add(cleanup);
            state = first.State;
        }

        (state, ImmutableArray<ReductionStep> greedy) = Greedy(state, rules, diagram.Elements.Length);
        foreach (ReductionStep step in greedy)
        {
            Verify(step, input, output, options);
            steps.Add(step);
        }

        bool limitExceeded = false;
        if (!IsOneBlock(state.Diagram) && options.MaxMoves > 0)
        {
            (ImmutableArray<ReductionStep> Steps, ReductionState Final)? found = TransferSearch.Find(state, rules, options.MoveRules ?? MoveRules, options, out limitExceeded);
            if (found is { } result)
            {
                foreach (ReductionStep step in result.Steps)
                {
                    Verify(step, input, output, options);
                    steps.Add(step);
                }

                state = result.Final;
            }
        }

        bool complete = IsOneBlock(state.Diagram);
        return new ReductionResult([.. steps], state, complete, complete ? state.TransferFunction(input, output) : null) { LimitExceeded = limitExceeded };
    }

    // All simple reductions, one after another, until nothing fits.
    internal static (ReductionState State, ImmutableArray<ReductionStep> Steps) Greedy(ReductionState state, ImmutableArray<IReductionRule> rules, int size)
    {
        List<ReductionStep> steps = [];
        int limit = 8 + (4 * size);
        for (int round = 0; round < limit; round++)
        {
            ReductionStep? step = NextStep(state, rules);
            if (step is null)
            {
                break;
            }

            steps.Add(step);
            state = step.After;
        }

        return (state, [.. steps]);
    }

    private static ReductionStep? NextStep(ReductionState state, ImmutableArray<IReductionRule> rules)
    {
        foreach (IReductionRule rule in rules)
        {
            RuleMatch? match = rule.FindMatches(state).FirstOrDefault();
            if (match is not null)
            {
                return rule.Apply(state, match);
            }
        }

        return null;
    }

    // After every step the transfer function from the input to the output must be the same (docs/MATH.md §9).
    private static void Verify(ReductionStep step, string input, string output, ReductionOptions options)
    {
        RationalFunction? before = step.Before.TransferFunction(input, output);
        RationalFunction? after = step.After.TransferFunction(input, output);
        bool same = before is null || after is null
            ? before is null && after is null
            : options.ExactCheck ? RationalFunction.IsEquivalent(before, after) : RationalFunction.ProbablyEqual(before, after, options.Seed);
        if (!same)
        {
            throw new ReductionCheckException(step.RuleId, $"Reguła „{step.Title}” ({step.RuleId}) zmieniła transmitancję {input} → {output}. To błąd programu.");
        }
    }

    internal static bool IsOneBlock(Diagram diagram) =>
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
