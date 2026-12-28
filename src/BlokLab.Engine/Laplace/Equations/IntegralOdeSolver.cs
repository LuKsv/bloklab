// Kolekcje niezmienne i atrybuty; potem algebra, wzory, odwrotna transformata i rozwiązania.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Solves an integro-differential equation <c>aₙx⁽ⁿ⁾ + … + a₀x + c·∫₀ᵗ x(τ)dτ = f(t)</c> (LRR-016): the integral goes to
/// X(s)/s by W6, the equation in s is multiplied by s, X(s) is inverted; the check differentiates the equation (an ordinary
/// equation of order n + 1 with one more condition from the equation at 0⁺), solves it and compares the transforms exactly.
/// </summary>
// Równanie całkowo-różniczkowe: W6, X(s), oryginał i sprawdzenie pochodną równania.
public static class IntegralOdeSolver
{
    // Znak transformaty.
    private const string LaplaceSign = "ℒ";

    /// <summary>The steps, X(s) and x(t); false with a Polish message when it cannot be solved.</summary>
    // Rozwiązuje równanie z całką; przy niepowodzeniu podaje powód po polsku.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Warunki nie mogą być null.
        ArgumentNullException.ThrowIfNull(conditions);
        // Na razie brak.
        solution = null;
        // Z opóźnieniem albo impulsem…
        if (!ode.Shifted.IsEmpty)
        {
            // …jeszcze nie.
            error = "Równanie z całką ∫ i jednocześnie ze skokiem opóźnionym albo impulsem nie jest jeszcze obsługiwane. Wpisz wymuszenie bez przesunięcia w czasie.";
            // Porażka.
            return false;
        }

        // Rząd (najwyższa pochodna; 0, gdy jest sama niewiadoma).
        int order = ode.Order;
        // Równanie zróżniczkowane (każdy wyraz o rząd wyżej, całka przechodzi w x).
        LinearOde derived = Differentiated(ode);
        // Dodatkowy warunek z równania w 0⁺: aₙx⁽ⁿ⁾(0⁺) = f(0⁺) − Σ aₖx⁽ᵏ⁾(0⁺).
        RationalFunction extra = (TimeCalculus.ValueAtZero(ode.Forcing) - Enumerable.Range(0, order).Aggregate(RationalFunction.Zero, (sum, k) => sum + (ode.Coefficients[k] * conditions[k]))) / ode.Coefficients[order];
        // Warunki równania zróżniczkowanego.
        RationalFunction[] derivedConditions = [.. conditions, extra];
        // Rozwiązanie równania zróżniczkowanego (niezależna droga)…
        if (!OdeSolver.TrySolve(derived, derivedConditions, out OdeSolution? check, out error))
        {
            // …nie wyszło.
            return false;
        }

        // Prawa strona w s: transformata wymuszenia i warunki.
        RationalFunction right = ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // Dla każdej pochodnej…
        for (int k = 1; k <= order; k++)
        {
            // …warunki razy współczynnik.
            right += (InitialPart(conditions, k) * ode.Coefficients[k]).ToRational();
        }

        // s.
        RationalFunction s = ParamPolynomial.S.ToRational();
        // Wielomian przy X(s) pomnożony przez s: s·P(s) + c.
        RationalFunction multiplied = (s * ParamPolynomial.FromAscending(ode.Coefficients).ToRational()) + ode.Integral;
        // X(s).
        RationalFunction transform = s * right / multiplied;
        // Wynik w czasie (z drogi przez pochodną).
        ImmutableArray<ParamTimeTerm> result = check.Result;
        // Transformata wyniku zgodna z X(s)…
        if (result.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()) != transform)
        {
            // …błąd programu.
            error = "Dwie drogi (W6 i pochodna równania) dały różne wyniki: to błąd programu. Zgłoś to zadanie.";
            // Porażka.
            return false;
        }

        // Kroki.
        List<SolutionStep> steps =
        [
            // Dane.
            GivenStep(ode, conditions),
            // Elementy.
            ElementsStep(2, ode, conditions),
            // Równanie w s i X(s).
            TransformStep(3, ode, right, multiplied, transform),
        ];
        // Oryginał z tablicy lub residuów…
        if (OriginalExplainer.TryExplain(new SFunctionTask(ode.TransformName, transform, BigRational.Zero), out Solution? inverse, out _))
        {
            // …jego kroki bez „Dane”…
            foreach (SolutionStep step in inverse.Steps.Where(step => step.RuleId != "blocks.data"))
            {
                // …przenumerowane.
                steps.Add(new SolutionStep(steps.Count + 1, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
            }
        }

        // x(t).
        MathNode x = new MathNode.Evaluated(ode.UnknownSymbol, new MathNode.Symbol("t"));
        // Wynik.
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "wynik", Text("Oryginał X(s) to szukane rozwiązanie równania całkowo-różniczkowego."), [MathNode.EquationOf(x, new MathNode.Boxed(TimeDisplay.Sum(result)))]));
        // Sprawdzenie pochodną równania.
        steps.Add(CheckStep(steps.Count + 1, ode, derived, derivedConditions, result));
        // Rozwiązanie.
        solution = new OdeSolution(
            new Solution("Równanie całkowo-różniczkowe", "Metoda transformaty Laplace’a: całka ∫₀ᵗ x(τ)dτ przechodzi w X(s)/s (W6); sprawdzenie przez pochodną równania.", steps, MathNode.EquationOf(x, TimeDisplay.Sum(result)), [],
                ["pochodna równania (równanie różniczkowe rzędu wyżej)", "transformata wyniku równa X(s)"]),
            transform,
            result);
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // The equation differentiated term by term: x⁽ᵏ⁾ → x⁽ᵏ⁺¹⁾, ∫x → x, f → f′ (for t > 0).
    private static LinearOde Differentiated(LinearOde ode)
    {
        // Wyrazy jednej strony po zróżniczkowaniu.
        static IEnumerable<OdeTerm> Side(IEnumerable<OdeTerm> terms) => terms.SelectMany(term => term.IsUnknown
            ? [term with { Order = term.Order + 1 }]
            : TimeCalculus.Derivative([term.KnownWithCoefficient!]).Select(d => new OdeTerm(d.Coefficient, 0, d.WithCoefficient(RationalFunction.One))));
        // Równanie zróżniczkowane.
        return new LinearOde(ode.Unknown, Side(ode.Left), Side(ode.Right), ode.Notation);
    }

    // Wielomian warunków do pochodnej rzędu k.
    private static ParamPolynomial InitialPart(IReadOnlyList<RationalFunction> conditions, int order) =>
        ParamPolynomial.FromAscending(Enumerable.Range(0, order).Select(power => conditions[order - 1 - power]));

    // x⁽ᵏ⁾(0⁺).
    private static MathNode AtZero(LinearOde ode, int order) =>
        new MathNode.Evaluated(ode.DerivativeNode(order), new MathNode.OneSided(new MathNode.Number(BigRational.Zero)));

    // ℒ{…}.
    private static MathNode L(MathNode argument) => new MathNode.Function(LaplaceSign, argument, FunctionBrackets.Curly);

    // X(s).
    private static MathNode TransformOf(LinearOde ode) => new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S);

    // Opis z jednego zdania.
    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();

    // Krok „Dane”.
    private static SolutionStep GivenStep(LinearOde ode, IReadOnlyList<RationalFunction> conditions)
    {
        // Równanie i warunki.
        List<MathNode> formulas = [ode.ToMathNode(), .. Enumerable.Range(0, ode.Order).Select(k => MathNode.EquationOf(AtZero(ode, k), ParamValue.Signed(conditions[k])))];
        // Krok.
        return new SolutionStep(1, "Dane", "dane", Text("Równanie całkowo-różniczkowe: obok pochodnych jest całka niewiadomej od 0 do t. Warunki początkowe w 0⁺, jak w zadaniu."), formulas);
    }

    // Krok elementów: W6 dla całki, W5 dla pochodnych, tablica dla wymuszenia.
    private static SolutionStep ElementsStep(int number, LinearOde ode, IReadOnlyList<RationalFunction> conditions)
    {
        // Całka (W6).
        List<MathNode> formulas = [MathNode.RowOf(MathNode.EquationOf(L(LinearOde.IntegralNode(ode.UnknownSymbol)), new MathNode.Fraction(TransformOf(ode), SDisplay.S)), new MathNode.Text("  (W6)"))];
        // Pochodne od najwyższej…
        for (int k = ode.Order; k >= 1; k--)
        {
            // …ℒ{x⁽ᵏ⁾} = sᵏX(s) − … z wartościami.
            formulas.Add(MathNode.EquationOf(L(ode.DerivativeNode(k)), MathNode.SumOf([MathNode.Plus(MathNode.ProductOf(SDisplay.PowerOfS(k), TransformOf(ode))), .. SDisplay.PolynomialTerms(InitialPart(conditions, k), negate: true)])));
        }

        // Wymuszenie niezerowe…
        if (!ode.Forcing.IsEmpty)
        {
            // …z tablicy.
            formulas.Add(MathNode.EquationOf(L(TimeDisplay.Sum(ode.Forcing)), DisplayBuilder.FromRational(ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()))));
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Transformata całki od 0 do t (W6): całkowanie w czasie to dzielenie przez s w dziedzinie s, bez żadnych warunków początkowych. ")
            .AddText("Pochodne jak zwykle wzorem W5 z warunkami w 0⁺, wymuszenie z tablicy.")
            .Build();
        // Krok.
        return new SolutionStep(number, "Rozpiszemy każdy element po kolei", "W6", body, formulas);
    }

    // Krok: równanie w s, mnożenie przez s, X(s).
    private static SolutionStep TransformStep(int number, LinearOde ode, RationalFunction right, RationalFunction multiplied, RationalFunction transform)
    {
        // P(s) + c/s.
        MathNode factor = MathNode.SumOf([.. SDisplay.PolynomialTerms(ParamPolynomial.FromAscending(ode.Coefficients), negate: false),
            new MathNode.SumTerm(ParamValue.IsNegative(ode.Integral), new MathNode.Fraction(ParamValue.Node(ParamValue.Abs(ode.Integral)), SDisplay.S))]);
        // Wzory.
        List<MathNode> formulas =
        [
            // (P(s) + c/s)·X(s) = prawa.
            MathNode.EquationOf(MathNode.ProductOf(new MathNode.Group(factor), TransformOf(ode)), DisplayBuilder.FromRational(right)),
            // (s·P(s) + c)·X(s) = s·prawa.
            MathNode.EquationOf(MathNode.ProductOf(new MathNode.Group(SDisplay.Polynomial(ParamPolynomial.FromPolynomial(multiplied.Numerator))), TransformOf(ode)), DisplayBuilder.FromRational(ParamPolynomial.S.ToRational() * right)),
            // X(s).
            MathNode.EquationOf(TransformOf(ode), new MathNode.Boxed(DisplayBuilder.FromRational(transform))),
        ];
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Zbieramy wyrazy z X(s) po lewej. Ułamek 1/s od całki usuwamy, mnożąc obie strony przez s; potem dzielimy przez wielomian przy X(s).")
            .Build();
        // Krok.
        return new SolutionStep(number, "Równanie w s i transformata X(s)", "rownanie.s", body, formulas);
    }

    // Krok sprawdzenia: pochodna równania, warunek z równania w 0⁺ i podstawienie.
    private static SolutionStep CheckStep(int number, LinearOde ode, LinearOde derived, RationalFunction[] conditions, ImmutableArray<ParamTimeTerm> result)
    {
        // Spełnia równanie zróżniczkowane.
        bool holds = OdeSubstitution.Holds(derived, result);
        // Warunki (także dodatkowy).
        bool start = Enumerable.Range(0, conditions.Length).All(k => TimeCalculus.ValueAtZero(TimeCalculus.Derivative(result, k)) == conditions[k]);
        // Wzory.
        List<MathNode> formulas =
        [
            // Równanie zróżniczkowane.
            derived.ToMathNode(),
            // Warunek z równania w 0⁺.
            MathNode.RowOf(MathNode.EquationOf(AtZero(ode, ode.Order), ParamValue.Signed(conditions[^1])), new MathNode.Text("  — z równania w chwili 0⁺ (całka od 0 do 0 jest zerem)")),
        ];
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Różniczkujemy równanie stronami: całka przechodzi w samą niewiadomą, każda pochodna o rząd wyżej. ")
            .AddText("Brakujący warunek bierzemy z równania w chwili 0⁺. Wynik spełnia równanie zróżniczkowane i wszystkie warunki, a jego transformata jest dokładnie równa X(s).")
            .Build();
        // Krok.
        return new SolutionStep(number, "Sprawdzenie: pochodna równania", "sprawdzenie.calka", body, formulas, kind: StepKind.Check,
            verdict: holds && start ? "zgodne z równaniem zróżniczkowanym i z warunkami" : "niezgodne z równaniem zróżniczkowanym: to błąd programu");
    }
}
