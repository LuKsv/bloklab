// Kolekcje niezmienne; potem przestrzenie nazw algebry, grafu sygnałów i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// The greedy driver of the simple reductions (docs/MATH.md §8, point 3): tidying, then, in this order of priority,
/// series connection, parallel connection, merging of junctions and feedback, always taking the first match in a fixed
/// order (along the diagram from its beginning), until one block is left or nothing fits.
/// </summary>
// Silnik przekształceń: proste reguły, potem przesunięcia, każdy krok sprawdzany; klasa statyczna.
public static class ReductionEngine
{
    /// <summary>The rules that move branches and junction inputs (docs/MATH.md §3.1–§3.5), in the fixed order of the search.</summary>
    // Reguły przesuwania (lista obiektów różnych klas za jednym interfejsem).
    public static ImmutableArray<IReductionRule> MoveRules { get; } =
        [new BranchBeforeBlockRule(), new SumInputBehindBlockRule(), new BranchAfterBlockRule(), new SumInputBeforeBlockRule(), new SumSwapRule()];

    /// <summary>The simple rules in order of priority.</summary>
    // Reguły proste: szeregowe, równoległe, sumatory, sprzężenie.
    public static ImmutableArray<IReductionRule> SimpleRules { get; } = [new SeriesRule(), new ParallelRule(), new SumMergeRule(), new FeedbackRule()];

    /// <summary>Reduces the diagram with the simple rules.</summary>
    /// <param name="diagram">Diagram with one input and one output to reduce.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <param name="options">Rules and the kind of check; defaults when null.</param>
    /// <exception cref="ReductionCheckException">A step changed the transfer function (a bug in the rule).</exception>
    // Przekształca schemat do jednego bloku.
    public static ReductionResult Solve(Diagram diagram, string input, string output, ReductionOptions? options = null)
    {
        // Ustawienia (domyślne, gdy brak).
        options ??= new ReductionOptions();
        // Reguły.
        ImmutableArray<IReductionRule> rules = options.Rules ?? SimpleRules;
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście nie może być null.
        ArgumentNullException.ThrowIfNull(input);
        // Wyjście nie może być null.
        ArgumentNullException.ThrowIfNull(output);
        // Numerujemy węzły.
        diagram = ReductionState.NumberNodes(diagram);
        // Przygotowanie (superpozycja, wybór wyjścia).
        (ReductionState state, List<ReductionStep> steps) = ReductionPreparation.Prepare(diagram, input, output);
        // Dla każdego kroku przygotowania…
        foreach (ReductionStep preparation in steps)
        {
            // …sprawdzamy.
            Verify(preparation, input, output, options);
        }

        // Porządkowanie na start.
        CleanupResult first = ReductionCleanup.Run(state);
        // Coś uporządkowano…
        if (first.Actions.Length > 0)
        {
            // …krok…
            ReductionStep cleanup = CleanupStep(state, first);
            // …sprawdzamy…
            Verify(cleanup, input, output, options);
            // …dodajemy…
            steps.Add(cleanup);
            // …nowy stan.
            state = first.State;
        }

        // Najpierw sprzężenia jednostkowe (gdy włączone)…
        if (options.UnityFeedback)
        {
            // …stosujemy…
            (state, ImmutableArray<ReductionStep> unity) = Greedy(state, [new UnityFeedbackRule()], diagram.Elements.Length);
            // …dla każdego kroku…
            foreach (ReductionStep step in unity)
            {
                // …sprawdzamy…
                Verify(step, input, output, options);
                // …dodajemy.
                steps.Add(step);
            }
        }

        // Reguły proste po kolei.
        (state, ImmutableArray<ReductionStep> greedy) = Greedy(state, rules, diagram.Elements.Length);
        // Dla każdego kroku…
        foreach (ReductionStep step in greedy)
        {
            // …sprawdzamy…
            Verify(step, input, output, options);
            // …dodajemy.
            steps.Add(step);
        }

        // Czy przekroczono limit.
        bool limitExceeded = false;
        // Nie jeden blok, wolno przesuwać…
        if (!IsOneBlock(state.Diagram) && options.MaxMoves > 0)
        {
            // …reguły przesuwania…
            ImmutableArray<IReductionRule> moves = options.MoveRules ?? MoveRules;
            // …szukamy przesunięć…
            (ImmutableArray<ReductionStep> Steps, ReductionState Final)? found = TransferSearch.Find(state, rules, moves, options, out limitExceeded);
            // …nie znaleziono…
            if (found is null && options.UseBranchThroughSum)
            {
                // Advanced stage (docs/MATH.md §3.8): only when the search without it did not finish.
                found = TransferSearch.Find(state, rules, [.. moves, new BranchThroughSumRule()], options, out bool advancedLimit);
                // …limit.
                limitExceeded |= advancedLimit;
            }

            // …znaleziono…
            if (found is { } result)
            {
                // …dla każdego kroku…
                foreach (ReductionStep step in result.Steps)
                {
                    // …sprawdzamy…
                    Verify(step, input, output, options);
                    // …dodajemy…
                    steps.Add(step);
                }

                // …stan końcowy.
                state = result.Final;
            }
        }

        // Czy do końca.
        bool complete = IsOneBlock(state.Diagram);
        // Nie, a wolno użyć Masona…
        if (!complete && options.MasonFallback)
        {
            // …wynik Masona…
            RationalFunction? mason = MasonSolver.Solve(diagram, input, output).Result;
            // …krok…
            steps.Add(FallbackStep(state, input, output, mason));
            // …wynik.
            return new ReductionResult(ClearerLayouts(steps, options.ClearerLayout, input, output), state, false, mason) { LimitExceeded = limitExceeded, UsedMasonFallback = true };
        }

        // Do końca i wynik trzeba zapisać inaczej…
        if (complete && ResultFormStep(state, input, output) is ReductionStep form)
        {
            // …krok postaci wyniku.
            steps.Add(form);
        }

        // Wynik.
        return new ReductionResult(ClearerLayouts(steps, options.ClearerLayout, input, output), state, complete, complete ? state.TransferFunction(input, output) : null) { LimitExceeded = limitExceeded };
    }

    // Display only: every diagram of the steps is drawn around the same main path (StepSpineLayout): the line from the
    // input to the output is straight and keeps its place, so each step shows only its change; the reduction is untouched.
    private static ImmutableArray<ReductionStep> ClearerLayouts(List<ReductionStep> steps, bool enabled, string input, string output)
    {
        // Wyłączone albo brak kroków…
        if (!enabled || steps.Count == 0)
        {
            // …bez zmian.
            return [.. steps];
        }

        // The pictures in order: the task, then after every step (a step that does not start where the last one ended
        // starts a picture of its own).
        var pictures = new List<Diagram>();
        // Numer rysunku przed krokiem.
        var beforeIndex = new int[steps.Count];
        // Numer rysunku po kroku.
        var afterIndex = new int[steps.Count];
        // Dla każdego kroku…
        for (int i = 0; i < steps.Count; i++)
        {
            // …nowy rysunek przed…
            if (pictures.Count == 0 || !steps[i].Before.Diagram.Equals(pictures[^1]))
            {
                // …dodajemy…
                pictures.Add(steps[i].Before.Diagram);
            }

            // …numer…
            beforeIndex[i] = pictures.Count - 1;
            // …nowy rysunek po…
            if (!steps[i].After.Diagram.Equals(pictures[^1]))
            {
                // …dodajemy…
                pictures.Add(steps[i].After.Diagram);
            }

            // …numer.
            afterIndex[i] = pictures.Count - 1;
        }

        // Zadanie.
        Diagram task = pictures[0];
        // Układamy wszystkie rysunki.
        ImmutableArray<Diagram> drawn = Layout.StepSpineLayout.Arrange(pictures, task.FindByName(input)?.Id, task.FindByName(output)?.Id);
        // Kroki z nowymi rysunkami.
        return [.. steps.Select((step, i) => step with { Before = step.Before.WithDiagram(drawn[beforeIndex[i]]), After = step.After.WithDiagram(drawn[afterIndex[i]]) })];
    }

    // All simple reductions, one after another, until nothing fits.
    internal static (ReductionState State, ImmutableArray<ReductionStep> Steps) Greedy(ReductionState state, ImmutableArray<IReductionRule> rules, int size)
    {
        // Kroki.
        List<ReductionStep> steps = [];
        // Limit.
        int limit = 8 + (4 * size);
        // Rundy…
        for (int round = 0; round < limit; round++)
        {
            // …następny krok…
            ReductionStep? step = NextStep(state, rules);
            // …brak…
            if (step is null)
            {
                // …koniec…
                break;
            }

            // …dodajemy…
            steps.Add(step);
            // …nowy stan.
            state = step.After;
        }

        // Wynik.
        return (state, [.. steps]);
    }

    // Pierwszy pasujący krok.
    private static ReductionStep? NextStep(ReductionState state, ImmutableArray<IReductionRule> rules)
    {
        // Dla każdej reguły po kolei…
        foreach (IReductionRule rule in rules)
        {
            // …pierwsze dopasowanie…
            RuleMatch? match = rule.FindMatches(state).FirstOrDefault();
            // …jest…
            if (match is not null)
            {
                // …stosujemy.
                return rule.Apply(state, match);
            }
        }

        // Nic nie pasuje.
        return null;
    }

    // After every step the transfer function from the input to the output must be the same (docs/MATH.md §9).
    private static void Verify(ReductionStep step, string input, string output, ReductionOptions options)
    {
        // Transmitancja przed.
        RationalFunction? before = step.Before.TransferFunction(input, output);
        // Transmitancja po.
        RationalFunction? after = step.After.TransferFunction(input, output);
        // Równe (dokładnie albo liczbowo).
        bool same = before is null || after is null
            ? before is null && after is null
            : options.ExactCheck ? RationalFunction.IsEquivalent(before, after) : RationalFunction.ProbablyEqual(before, after, options.Seed);
        // Różne…
        if (!same)
        {
            // …błąd programu.
            throw new ReductionCheckException(step.RuleId, $"Reguła „{step.Title}” ({step.RuleId}) zmieniła transmitancję {input} → {output}. To błąd programu.");
        }
    }

    // Czy schemat to jedno wejście, jeden blok i jedno wyjście.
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
        // Ostatni blok.
        BlockElement block = state.Diagram.Elements.OfType<BlockElement>().Single();
        // Transmitancja.
        RationalFunction? transfer = state.TransferFunction(input, output);
        // Brak definicji…
        if (!state.Definitions.TryGetValue(block.Id, out string? definition))
        {
            // …bez kroku.
            return null;
        }

        // Czytamy definicję.
        ParseResult written = ExprParser.Parse(definition);
        // Błąd…
        if (transfer is null || !written.IsSuccess)
        {
            // …bez kroku.
            return null;
        }

        // Lewa strona: Y/U.
        MathNode left = new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input)));
        // Przed uproszczeniem.
        MathNode unsimplified = MathNode.EquationOf(left, DisplayBuilder.FromExpr(written.Value!));
        // Po uproszczeniu.
        MathNode simplified = MathNode.EquationOf(left, DisplayBuilder.FromRational(transfer));
        // Takie same…
        if (TextFormatter.Format(unsimplified) == TextFormatter.Format(simplified))
        {
            // …bez kroku.
            return null;
        }

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Zapisujemy wynik w postaci ułamka: mnożymy licznik i mianownik przez wspólny mianownik wszystkich ułamków i skracamy wspólne czynniki. ")
            .AddText("Mianownik zaczyna się od wyrazu wolnego, a symbole stoją w ustalonym porządku.");
        // Krok.
        return new ReductionStep("result-form", "Postać wyniku", [block.Id], state, state, [unsimplified, simplified], description.Build(), SolutionStep.ElementHighlights.Empty);
    }

    // The last step when the reduction did not finish: the result by Mason's formula and the message about it.
    private static ReductionStep FallbackStep(ReductionState state, string input, string output, RationalFunction? result)
    {
        // Y/U.
        MathNode transfer = new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input)));
        // Wzór albo „Układ osobliwy”.
        MathNode formula = result is null ? new MathNode.Text("Układ osobliwy") : MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result));
        // Krok.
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

    // Krok porządkowania.
    private static ReductionStep CleanupStep(ReductionState before, CleanupResult cleanup)
    {
        // Opis.
        RichTextBuilder description = new();
        // Dla każdej czynności…
        for (int index = 0; index < cleanup.Actions.Length; index++)
        {
            // …opis.
            description.AddText(index == 0 ? cleanup.Actions[index].Description : " " + cleanup.Actions[index].Description);
        }

        // Krok.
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
