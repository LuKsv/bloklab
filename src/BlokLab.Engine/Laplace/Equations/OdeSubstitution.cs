// Niezmienne tablice.
using System.Collections.Immutable;
// Wzory do wyświetlenia.
using BlokLab.Algebra.Display;
// Kroki rozwiązania.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The full check of a result (LRR-008): x(t) and its derivatives put into the left side, compared with the right side
/// symbolically, as an identity for every t &gt; 0 (not only at t = 0).
/// </summary>
// Podstawienie wyniku do równania (klasa statyczna).
public static class OdeSubstitution
{
    // Zmienna czasu.
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>The left side minus the right side after putting <paramref name="result"/> in; empty when the equation holds for every t.</summary>
    // Reszta: lewa strona minus prawa.
    public static ImmutableArray<ParamTimeTerm> Residual(LinearOde ode, IEnumerable<ParamTimeTerm> result)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Reszta z pochodnych liczonych raz.
        return Residual(ode, TimeCalculus.Derivatives(result, ode.Order));
    }

    /// <summary>The residual from the derivatives of orders 0 … order of the result (<see cref="TimeCalculus.Derivatives"/>).</summary>
    // Reszta z gotowych pochodnych.
    public static ImmutableArray<ParamTimeTerm> Residual(LinearOde ode, IReadOnlyList<ImmutableArray<ParamTimeTerm>> derivatives)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Pochodne nie mogą być null.
        ArgumentNullException.ThrowIfNull(derivatives);
        // Lewa strona minus prawa, po zebraniu wyrazów.
        return TimeCalculus.Combine(LeftTerms(ode, derivatives).Concat(ode.Forcing.Select(t => t.WithCoefficient(-t.Coefficient))));
    }

    // Wyrazy lewej strony: Σ aₖ x⁽ᵏ⁾ (bez zbierania).
    private static IEnumerable<ParamTimeTerm> LeftTerms(LinearOde ode, IReadOnlyList<ImmutableArray<ParamTimeTerm>> derivatives) =>
        // Każda pochodna razy współczynnik.
        Enumerable.Range(0, ode.Order + 1).SelectMany(k => derivatives[k].Select(t => t.WithCoefficient(t.Coefficient * ode.Coefficients[k])));

    /// <summary>True when <paramref name="result"/> makes <paramref name="ode"/> an identity for every t &gt; 0.</summary>
    // Czy równanie jest spełnione dla każdego t.
    public static bool Holds(LinearOde ode, IEnumerable<ParamTimeTerm> result) => Residual(ode, result).IsEmpty;

    /// <summary>
    /// The step „Podstawienie wyniku do równania”: every derivative, the left side with them put in, collected, and the right side;
    /// the verdict says whether it is an identity.
    /// </summary>
    // Krok pełnego podstawienia (poziom „Bardzo szczegółowo”).
    public static SolutionStep Step(int number, LinearOde ode, IEnumerable<ParamTimeTerm> result)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Pochodne od rzędu 0 do najwyższego, liczone raz.
        ImmutableArray<ImmutableArray<ParamTimeTerm>> d = TimeCalculus.Derivatives(result, ode.Order);
        // Wzory.
        var formulas = new List<MathNode>();
        // Pochodne od x(t) do najwyższej…
        for (int k = 0; k <= ode.Order; k++)
        {
            // …każda w osobnym wierszu.
            formulas.Add(MathNode.EquationOf(Unknown(ode, k), TimeDisplay.Sum(d[k])));
        }

        // Lewa strona z podstawionymi pochodnymi (od najwyższej), każda w nawiasie.
        List<MathNode.SumTerm> substituted = [.. Enumerable.Range(0, ode.Order + 1).Reverse()
            .Where(k => !ode.Coefficients[k].IsZero)
            .Select(k => ParamValue.Term(ode.Coefficients[k], new MathNode.Group(TimeDisplay.Sum(d[k]))))];
        // Lewa strona po zebraniu wyrazów.
        ImmutableArray<ParamTimeTerm> left = TimeCalculus.Combine(LeftTerms(ode, d));
        // Tożsamość?
        bool holds = Residual(ode, d).IsEmpty;
        // Wiersz: L = podstawienie = zebrane, a obok prawa strona.
        formulas.Add(MathNode.EquationOf(
            LeftSide(ode),
            substituted is [{ Negative: false } one] ? one.Node : MathNode.SumOf(substituted),
            TimeDisplay.Sum(left)));
        // Prawa strona.
        formulas.Add(MathNode.EquationOf(new MathNode.Text("prawa strona"), TimeDisplay.Sum(ode.Forcing)));
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText(holds
                ? $"Podstawiamy {ode.Unknown}(t) i jego pochodne do lewej strony i zbieramy wyrazy: wychodzi dokładnie prawa strona, więc równanie jest spełnione dla każdego t > 0, a nie tylko w t = 0."
                : "Po podstawieniu lewa strona nie jest równa prawej: to błąd programu.")
            .Build();
        // Krok sprawdzenia z werdyktem.
        return new SolutionStep(number, "Podstawienie wyniku do równania", "sprawdzenie.rownanie", body, formulas, kind: StepKind.Check,
            verdict: holds ? "zgodne z równaniem dla każdego t > 0" : "niezgodne z równaniem: to błąd programu");
    }

    // x(t), x′(t), x″(t)…
    private static MathNode Unknown(LinearOde ode, int order) =>
        // Zero: sama funkcja, inaczej pochodna.
        new MathNode.Evaluated(order == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order), Time);

    // Lewa strona równania: a₂x″(t) + a₁x′(t) + a₀x(t).
    private static MathNode LeftSide(LinearOde ode)
    {
        // Składniki od najwyższej pochodnej.
        List<MathNode.SumTerm> terms = [.. Enumerable.Range(0, ode.Order + 1).Reverse()
            .Where(k => !ode.Coefficients[k].IsZero)
            .Select(k => ParamValue.Term(ode.Coefficients[k], Unknown(ode, k)))];
        // Jeden dodatni sam, inaczej suma.
        return terms is [{ Negative: false } one] ? one.Node : MathNode.SumOf(terms);
    }
}
