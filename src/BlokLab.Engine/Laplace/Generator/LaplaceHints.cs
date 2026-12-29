// Atrybuty null; potem algebra, równania, transformata odwrotna i zapis zadań.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>
/// „Podpowiedź” in the practice mode (LDZ-024): what to do next, as the name of the rule and its general formula, never with
/// the numbers of the task substituted and never the result of the step. Three levels, from the plan to the formulas.
/// </summary>
// Podpowiedzi do zadań z generatora (klasa statyczna).
public static class LaplaceHints
{
    /// <summary>How many levels of hints there are.</summary>
    // Liczba poziomów.
    public const int Levels = 3;

    /// <summary>The hint of <paramref name="level"/> (1 to <see cref="Levels"/>; more is the last level) for <paramref name="task"/>.</summary>
    // Podpowiedź danego poziomu.
    public static string For(GeneratedLaplaceTask task, int level)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Poziom 1…3.
        int at = Math.Clamp(level, 1, Levels);
        // Rodzaje czynników mianownika i opóźnienie.
        (bool multiple, bool complex, bool delayed) = Shape(task);
        // Oryginał…
        if (task.Kind == GeneratedTaskKind.Original)
        {
            // …plan, metoda, tablica.
            return at switch
            {
                // Plan.
                1 => (delayed ? "Najpierw odłóż e^(−τs): twierdzenie o przesunięciu (W3) mówi, że ℒ⁻¹[e^(−τs)F(s)] = f(t − τ)·1(t − τ). " : "")
                    + "Rozłóż F(s) na ułamki proste: każdy czynnik mianownika daje swój ułamek, a czynnik w potędze n daje n ułamków.",
                // Metoda dla biegunów.
                2 => Method(multiple, complex),
                // Tablica.
                _ => Table(complex, delayed),
            };
        }

        // Równanie: transformata, X(s), odwrotna.
        return at switch
        {
            // Transformata obu stron.
            1 => "Przekształć obie strony równania (W5): ℒ{x′} = sX(s) − x(0⁺), ℒ{x″} = s²X(s) − s·x(0⁺) − x′(0⁺); prawą stronę z tablicy transformat.",
            // X(s).
            2 => "Wyznacz X(s): wyrazy z warunkami początkowymi przenieś na prawą stronę i podziel przez wielomian charakterystyczny aₙsⁿ + … + a₁s + a₀. "
                + Method(multiple, complex),
            // Tablica.
            _ => Table(complex, delayed),
        };
    }

    // Metoda rozkładu według biegunów.
    private static string Method(bool multiple, bool complex) =>
        // Residua, potęgi, trójmian.
        "Stałe ułamków: biegun pojedynczy sₖ daje Res = [(s − sₖ)·F(s)·e^(st)] w s = sₖ"
        + (multiple ? "; biegun n-krotny: Res = 1/(n − 1)!·dⁿ⁻¹/dsⁿ⁻¹[(s − sₖ)ⁿ·F(s)·e^(st)] w s = sₖ" : "")
        + (complex ? "; trójmian bez pierwiastków rzeczywistych dopełnij do kwadratu: s² + ps + q = (s + p/2)² + (q − p²/4)" : "")
        + ".";

    // Wzory z tablicy potrzebne w zadaniu.
    private static string Table(bool complex, bool delayed) =>
        // Tablica.
        "Tablica: 1/(s − a) → e^(at), 1/(s − a)ⁿ → tⁿ⁻¹·e^(at)/(n − 1)!"
        + (complex ? ", (s − σ)/((s − σ)² + ω²) → e^(σt)·cos ωt, ω/((s − σ)² + ω²) → e^(σt)·sin ωt" : "")
        + (delayed ? ", e^(−τs)F(s) → f(t − τ)·1(t − τ)" : "")
        + ". Na końcu zsumuj oryginały wszystkich ułamków.";

    // Czy są bieguny wielokrotne, zespolone i opóźnienie.
    private static (bool Multiple, bool Complex, bool Delayed) Shape(GeneratedLaplaceTask task)
    {
        // Funkcja s i opóźnienie…
        if (!TryFunction(task, out RationalFunction? function, out bool delayed) || !InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out _))
        {
            // …nieznane: ogólnie.
            return (true, true, false);
        }

        // Czynniki mianownika.
        ExactFactorization factors = prepared.Denominator;
        // Rodzaje.
        return (factors.Factors.Any(factor => factor.Power > 1), factors.Factors.Any(factor => factor.Kind == ExactFactorKind.ComplexPair), delayed);
    }

    // F(s) albo X(s) zadania.
    private static bool TryFunction(GeneratedLaplaceTask task, [NotNullWhen(true)] out RationalFunction? function, out bool delayed)
    {
        // Na razie brak.
        (function, delayed) = (null, false);
        // Oryginał…
        if (task.Kind == GeneratedTaskKind.Original && TaskSFunctionParser.TryParse(task.Text, out SFunctionTask? image, out _))
        {
            // …F(s) i opóźnienie.
            (function, delayed) = (image.Function, !image.Delay.IsZero);
        }
        // Równanie…
        else if (OdeParser.TryParse(task.Text, out OdeTask? ode, out _) && OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _))
        {
            // …X(s).
            function = solution.Transform;
        }

        // Wynik.
        return function is not null;
    }
}
