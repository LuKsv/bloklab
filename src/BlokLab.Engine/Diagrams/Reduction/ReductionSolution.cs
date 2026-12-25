// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Builds <see cref="Solution"/> objects from the step-by-step reduction of a diagram (docs/MATH.md §8).</summary>
// Rozwiązanie metodą przekształceń; klasa statyczna.
public static class ReductionSolution
{
    /// <summary>The name of the method in the solution.</summary>
    // Nazwa metody.
    public const string Method = "Przekształcenia schematu";

    /// <summary>The rule id of the first step, which shows the diagram as it was drawn.</summary>
    // Id kroku startowego.
    public const string StartRuleId = "reduction.start";

    /// <summary>One solution for every input → output pair of the diagram, in the order of Mason's solver.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <param name="options">Options of the reduction; defaults when null.</param>
    // Rozwiązania dla wszystkich par wejście–wyjście.
    public static ImmutableArray<Solution> BuildAll(Diagram diagram, ReductionOptions? options = null)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Dla każdej pary.
        return [.. MasonSolver.SolveAll(diagram).Select(mason => Build(diagram, mason.InputName, mason.OutputName, options))];
    }

    /// <summary>The solution for one pair: the starting diagram (step 1), the reduction steps with diagram snapshots and highlights, and the result.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <param name="input">Name of the input.</param>
    /// <param name="output">Name of the output.</param>
    /// <param name="options">Options of the reduction; defaults when null.</param>
    // Rozwiązanie dla jednej pary.
    public static Solution Build(Diagram diagram, string input, string output, ReductionOptions? options = null)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście nie może być null.
        ArgumentNullException.ThrowIfNull(input);
        // Wyjście nie może być null.
        ArgumentNullException.ThrowIfNull(output);
        // Tytuł.
        string title = string.IsNullOrWhiteSpace(diagram.Title) ? $"Transmitancja {output}/{input}" : diagram.Title;
        // Wzór Masona (druga metoda).
        MasonResult mason = MasonSolver.Solve(diagram, input, output);
        // Układ osobliwy…
        if (mason.Result is null)
        {
            // …rozwiązanie bez kroków.
            return new Solution(title, Method, [], new MathNode.Text("Układ osobliwy"), mason.Message is null ? [] : [mason.Message]);
        }

        // Brak ścieżki…
        if (mason.Paths.IsEmpty)
        {
            // No path from the input to the output: nothing to transform, the transfer is zero.
            MathNode zero = MathNode.EquationOf(
                new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input))),
                DisplayBuilder.FromRational(mason.Result));
            // …zero.
            return new Solution(title, Method, [], zero, mason.Message is null ? [] : [mason.Message], ["Wzór Masona"]);
        }

        // Przekształcenia.
        ReductionResult reduction = ReductionEngine.Solve(diagram, input, output, options ?? new ReductionOptions { ClearerLayout = true });
        // Kroki: pierwszy to schemat wyjściowy.
        List<SolutionStep> steps =
        [
            new SolutionStep(1, "Schemat wyjściowy", StartRuleId, new RichTextBuilder().AddText($"Szukamy transmitancji {output}/{input}.").Build(), snapshot: diagram),
        ];
        // Dla każdego kroku…
        foreach (ReductionStep step in reduction.Steps)
        {
            // …rysunek i legenda…
            (Diagram shown, ImmutableArray<MathNode> legend) = ReductionLegend.Of(step.After);
            // …dodajemy.
            steps.Add(new SolutionStep(steps.Count + 1, step.Title, step.RuleId, step.Description, step.Formulas, shown, step.Highlights, legend));
        }

        // Transmitancja.
        RationalFunction transfer = reduction.Transfer ?? mason.Result;
        // Wynik.
        MathNode result = MathNode.EquationOf(
            new MathNode.Fraction(MathNode.FromSymbol(new Symbol(output)), MathNode.FromSymbol(new Symbol(input))),
            DisplayBuilder.FromRational(transfer));
        // Ostrzeżenia.
        string[] warnings = reduction.UsedMasonFallback ? [ReductionResult.FallbackMessage] : [];
        // Sprawdzone Masonem, gdy równe.
        string[] verifiedBy = transfer == mason.Result ? ["Wzór Masona"] : [];
        // Rozwiązanie.
        return new Solution(title, Method, steps, result, warnings, verifiedBy);
    }
}
