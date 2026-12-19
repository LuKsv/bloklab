using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.SignalFlow;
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
        diagram = ReductionState.NumberNodes(diagram);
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

        if (options.UnityFeedback)
        {
            (state, ImmutableArray<ReductionStep> unity) = Greedy(state, [new UnityFeedbackRule()], diagram.Elements.Length);
            foreach (ReductionStep step in unity)
            {
                Verify(step, input, output, options);
                steps.Add(step);
            }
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
            ImmutableArray<IReductionRule> moves = options.MoveRules ?? MoveRules;
            (ImmutableArray<ReductionStep> Steps, ReductionState Final)? found = TransferSearch.Find(state, rules, moves, options, out limitExceeded);
            if (found is null && options.UseBranchThroughSum)
            {
                // Advanced stage (docs/MATH.md §3.8): only when the search without it did not finish.
                found = TransferSearch.Find(state, rules, [.. moves, new BranchThroughSumRule()], options, out bool advancedLimit);
                limitExceeded |= advancedLimit;
            }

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
        if (!complete && options.MasonFallback)
        {
            RationalFunction? mason = MasonSolver.Solve(diagram, input, output).Result;
            steps.Add(FallbackStep(state, input, output, mason));
            return new ReductionResult(ClearerLayouts(steps, options.ClearerLayout, input, output), state, false, mason) { LimitExceeded = limitExceeded, UsedMasonFallback = true };
        }

        if (complete && ResultFormStep(state, input, output) is ReductionStep form)
        {
            steps.Add(form);
        }

        return new ReductionResult(ClearerLayouts(steps, options.ClearerLayout, input, output), state, complete, complete ? state.TransferFunction(input, output) : null) { LimitExceeded = limitExceeded };
    }

    // Display only: every diagram of the steps is drawn around the same main path (StepSpineLayout): the line from the
    // input to the output is straight and keeps its place, so each step shows only its change; the reduction is untouched.
    private static ImmutableArray<ReductionStep> ClearerLayouts(List<ReductionStep> steps, bool enabled, string input, string output)
    {
        if (!enabled || steps.Count == 0)
        {
            return [.. steps];
        }

        // The pictures in order: the task, then after every step (a step that does not start where the last one ended
        // starts a picture of its own).
        var pictures = new List<Diagram>();
        var beforeIndex = new int[steps.Count];
        var afterIndex = new int[steps.Count];
        for (int i = 0; i < steps.Count; i++)
        {
            if (pictures.Count == 0 || !steps[i].Before.Diagram.Equals(pictures[^1]))
            {
                pictures.Add(steps[i].Before.Diagram);
            }

            beforeIndex[i] = pictures.Count - 1;
            if (!steps[i].After.Diagram.Equals(pictures[^1]))
            {
                pictures.Add(steps[i].After.Diagram);
            }

            afterIndex[i] = pictures.Count - 1;
        }

        Diagram task = pictures[0];
        ImmutableArray<Diagram> drawn = Layout.StepSpineLayout.Arrange(pictures, task.FindByName(input)?.Id, task.FindByName(output)?.Id);
        return [.. steps.Select((step, i) => step with { Before = step.Before.WithDiagram(drawn[beforeIndex[i]]), After = step.After.WithDiagram(drawn[afterIndex[i]]) })];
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

    // The last step (docs/MATH.md §8, point 7): the block built by the steps, written out, becomes the result in the form
    // of §7 (numerator and denominator multiplied by the common denominator, common factors cancelled). Left out when
    // the block already is in that form.
    private static ReductionStep? ResultFormStep(ReductionState state, string input, string output)
    {
        BlockElement block = state.Diagram.Elements.OfType<BlockElement>().Single();
        RationalFunction? transfer = state.TransferFunction(input, output);
        if (!state.Definitions.TryGetValue(block.Id, out string? definition))
        {
            return null;
        }

        ParseResult written = ExprParser.Parse(definition);
        if (transfer is null || !written.IsSuccess)
        {
            return null;
        }

        MathNode left = new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input)));
        MathNode unsimplified = MathNode.EquationOf(left, DisplayBuilder.FromExpr(written.Value!));
        MathNode simplified = MathNode.EquationOf(left, DisplayBuilder.FromRational(transfer));
        if (TextFormatter.Format(unsimplified) == TextFormatter.Format(simplified))
        {
            return null;
        }

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Zapisujemy wynik w postaci ułamka: mnożymy licznik i mianownik przez wspólny mianownik wszystkich ułamków i skracamy wspólne czynniki. ")
            .AddText("Mianownik zaczyna się od wyrazu wolnego, a symbole stoją w ustalonym porządku.");
        return new ReductionStep("result-form", "Postać wyniku", [block.Id], state, state, [unsimplified, simplified], description.Build(), SolutionStep.ElementHighlights.Empty);
    }

    // The last step when the reduction did not finish: the result by Mason's formula and the message about it.
    private static ReductionStep FallbackStep(ReductionState state, string input, string output, RationalFunction? result)
    {
        MathNode transfer = new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input)));
        MathNode formula = result is null ? new MathNode.Text("Układ osobliwy") : MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result));
        return new ReductionStep(
            "mason-fallback",
            "Wynik wzorem Masona",
            [],
            state,
            state,
            [formula],
            new RichTextBuilder().AddText(ReductionResult.FallbackMessage).Build(),
            SolutionStep.ElementHighlights.Empty);
    }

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
