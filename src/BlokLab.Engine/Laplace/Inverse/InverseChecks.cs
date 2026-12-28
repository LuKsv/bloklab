// Biblioteki: algebra, funkcje czasu i kroki rozwiązania.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The checks every inverse transform ends with (LTR-021): next to ℒ{f} = F and a second method of the coefficients, the
/// initial and final values from the theorems W10 and W11 compared with the values of the result.
/// </summary>
// Wspólne sprawdzenia transformaty odwrotnej; klasa statyczna.
public static class InverseChecks
{
    /// <summary>
    /// Adds the step with W10 and W11 to <paramref name="steps"/> when at least one theorem applies, and then the name of the
    /// method to <paramref name="verified"/>; returns the comparison (it agrees when no theorem applies).
    /// </summary>
    // Krok wartości początkowej i końcowej.
    public static ValueCheck AddValues(List<SolutionStep> steps, RationalFunction function, TimeExpr original, List<string> verified)
    {
        // Lista kroków nie może być null.
        ArgumentNullException.ThrowIfNull(steps);
        // Lista metod nie może być null.
        ArgumentNullException.ThrowIfNull(verified);
        // Porównanie twierdzeń z wynikiem.
        ValueCheck values = LimitValues.Check(function, original);
        // Żadne twierdzenie nie działa…
        if (values.Initial.Applicable != true && values.Final.Applicable != true)
        {
            // …nic do pokazania.
            return values;
        }

        // Krok z twierdzeniami…
        SolutionStep step = LimitValues.CheckStep(steps.Count + 1, function, original);
        // …jako krok sprawdzenia, z werdyktem.
        steps.Add(new SolutionStep(step.Number, step.Title, step.RuleId, step.Body, step.Formulas, kind: StepKind.Check, verdict: values.Agrees ? "zgodne" : "niezgodne"));
        // Zgodne…
        if (values.Agrees)
        {
            // …zapisujemy metodę.
            verified.Add("wartość początkowa i końcowa");
        }

        // Wynik porównania.
        return values;
    }
}
