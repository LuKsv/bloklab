// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>
/// The level of detail of a solution (LTR-023): which steps are helpers (collapsible: notes, theory, checks by a second
/// method), and the solution with only the steps of a level, numbered again from 1.
/// </summary>
// Poziom szczegółowości rozwiązania; klasa statyczna.
public static class SolutionDetail
{
    /// <summary>True for a step that can be collapsed: the notes, the theory and every check but the main two.</summary>
    // Czy krok jest pomocniczy (zwijany).
    public static bool IsHelper(SolutionStep step)
    {
        // Krok nie może być null.
        ArgumentNullException.ThrowIfNull(step);
        // Według rodzaju kroku.
        return step.Kind switch
        {
            // Uwagi i teoria są pomocnicze.
            StepKind.Notes or StepKind.Theory => true,
            // Sprawdzenia poza transformatą wyniku i wartościami granicznymi też.
            StepKind.Check => !IsMainCheck(step),
            // Reszta to tok rozwiązania.
            _ => false,
        };
    }

    /// <summary>Whether <paramref name="step"/> is shown on <paramref name="level"/>.</summary>
    // Czy krok widać na danym poziomie.
    public static bool IsShown(SolutionStep step, DetailLevel level)
    {
        // Krok nie może być null.
        ArgumentNullException.ThrowIfNull(step);
        // Według poziomu.
        return level switch
        {
            // Krótko: bez sprawdzeń i pomocniczych.
            DetailLevel.Brief => step.Kind is not StepKind.Check && !IsHelper(step),
            // Normalnie: bez pomocniczych.
            DetailLevel.Normal => !IsHelper(step),
            // Bardzo szczegółowo: wszystko.
            _ => true,
        };
    }

    /// <summary>The solution with the steps of <paramref name="level"/>, numbered from 1; the result and the badge stay.</summary>
    // Rozwiązanie na danym poziomie szczegółowości.
    public static Solution Apply(Solution solution, DetailLevel level)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Wszystko…
        if (level == DetailLevel.Detailed)
        {
            // …bez zmian.
            return solution;
        }

        // Widoczne kroki.
        SolutionStep[] shown = [.. solution.Steps.Where(step => IsShown(step, level))];
        // Nowe numery od 1.
        IEnumerable<SolutionStep> numbered = shown.Select((step, i) => new SolutionStep(i + 1, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
        // To samo rozwiązanie z mniejszą liczbą kroków.
        return new Solution(solution.Title, solution.Method, numbered, solution.Result, solution.Warnings, solution.VerifiedBy);
    }

    // Główne sprawdzenia: transformata wyniku i wartości graniczne (i podstawienie do równania).
    private static bool IsMainCheck(SolutionStep step) =>
        step.RuleId == "laplace.values.check" || step.RuleId == "sprawdzenie" || step.Title.StartsWith("transformata wyniku", StringComparison.Ordinal);
}
