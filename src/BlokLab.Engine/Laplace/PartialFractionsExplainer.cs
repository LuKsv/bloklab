// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>Explains a partial fraction expansion: whole part, factors of the denominator, the form with unknowns, covering up for simple poles, comparing coefficients for the rest.</summary>
// Rozkład na ułamki proste krok po kroku; klasa statyczna.
public static class PartialFractionsExplainer
{
    /// <summary>The solution with steps; the result is the expansion and it is checked by adding the fractions up again.</summary>
    /// <param name="function">A rational function whose only symbol is <paramref name="variable"/>.</param>
    /// <param name="variable">The variable, usually <c>s</c>.</param>
    // Rozwiązanie z krokami.
    public static Solution Explain(RationalFunction function, Symbol variable)
    {
        // Funkcja nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Zmienna nie null.
        ArgumentNullException.ThrowIfNull(variable);
        // Rozkład.
        PartialFractions expansion = PartialFractions.Of(function, variable);
        // Licznik.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(function.Numerator, variable);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, variable);
        // Reszta po części całkowitej.
        UnivariatePolynomial rest = numerator - (expansion.WholePart * denominator);
        // Mianownik z czynnikami.
        FactoredPolynomial factored = FactoredPolynomial.Of(denominator);
        // F.
        MathNode name = new MathNode.Symbol("F");
        // Kroki.
        List<SolutionStep> steps = [];

        // Krok: funkcja.
        steps.Add(new SolutionStep(steps.Count + 1, "Funkcja do rozkładu", "laplace.pf.function",
            new RichTextBuilder().AddText("Rozkładamy funkcję wymierną na ułamki proste, czyli na sumę składników, które umiemy odwrócić transformatą Laplace'a.").Build(),
            [MathNode.EquationOf(MathNode.RowOf(name, Group(new MathNode.Symbol(variable.Letter.ToString()))), DisplayBuilder.FromRational(function))]));

        // Jest część całkowita…
        if (!expansion.WholePart.IsZero)
        {
            // …krok dzielenia.
            steps.Add(new SolutionStep(steps.Count + 1, "Część całkowita", "laplace.pf.whole",
                new RichTextBuilder().AddText("Stopień licznika nie jest mniejszy od stopnia mianownika, więc najpierw dzielimy wielomiany: funkcja to wielomian plus ułamek właściwy.").Build(),
                [MathNode.EquationOf(
                    DisplayBuilder.FromRational(function),
                    MathNode.SumOf(
                        MathNode.Plus(DisplayBuilder.FromPolynomial(expansion.WholePart.ToPolynomial(variable))),
                        MathNode.Plus(new MathNode.Fraction(DisplayBuilder.FromPolynomial(rest.ToPolynomial(variable)), DisplayBuilder.FromPolynomial(denominator.ToPolynomial(variable))))))]));
        }

        // Brak reszty…
        if (rest.IsZero)
        {
            // …koniec.
            return Finish(function, variable, expansion, steps);
        }

        // Krok: rozkład mianownika.
        steps.Add(new SolutionStep(steps.Count + 1, "Rozkład mianownika", "laplace.pf.denominator",
            new RichTextBuilder().AddText("Mianownik rozkładamy na czynniki. Każdy czynnik (i każda jego potęga) da jeden ułamek prosty.").Build(),
            [MathNode.EquationOf(DisplayBuilder.FromPolynomial(denominator.ToPolynomial(variable)), factored.ToMathNode(variable))]));

        // One slot per factor power, named A1, A2, … in the order of the expansion.
        List<(PolynomialFactor Factor, int Power, string Label)> slots = [];
        // Dla każdego czynnika…
        foreach (PolynomialFactor factor in factored.Factors)
        {
            // …i potęgi…
            for (int power = 1; power <= factor.Power; power++)
            {
                // …miejsce na stałą.
                slots.Add((factor, power, (slots.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        // Postać rozkładu.
        List<MathNode.SumTerm> form = [];
        // Dla każdego miejsca…
        foreach ((PolynomialFactor factor, int power, string label) in slots)
        {
            // …stała albo (As + B)…
            MathNode top = factor.Polynomial.Degree == 1
                ? new MathNode.Symbol("A", label)
                : MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol("A", label), new MathNode.Symbol(variable.Letter.ToString()))), MathNode.Plus(new MathNode.Symbol("B", label)));
            // …ułamek.
            form.Add(MathNode.Plus(new MathNode.Fraction(top, BaseNode(factor.Polynomial, power, variable))));
        }

        // Krok: postać z niewiadomymi.
        steps.Add(new SolutionStep(steps.Count + 1, "Postać rozkładu", "laplace.pf.form",
            new RichTextBuilder().AddText("Zapisujemy rozkład z niewiadomymi współczynnikami: stała nad czynnikiem liniowym, a nad czynnikiem kwadratowym wielomian stopnia pierwszego.").Build(),
            [MathNode.EquationOf(DisplayBuilder.FromRational(new RationalFunction(rest.ToPolynomial(variable), denominator.ToPolynomial(variable))), MathNode.SumOf(form))]));

        // Simple rational poles are found by covering up, the rest by comparing coefficients.
        List<MathNode> cover = [];
        // Porównanie współczynników.
        List<MathNode> compare = [];
        // Dla każdego miejsca…
        foreach ((PolynomialFactor factor, int power, string label) in slots)
        {
            // …znaleziony ułamek…
            PartialFractionTerm? term = expansion.Terms.FirstOrDefault(t => t.Base == factor.Polynomial && t.Power == power);
            // …biegun pojedynczy wymierny…
            bool simpleRational = factor.Polynomial.Degree == 1 && factor.Power == 1;
            // …tak…
            if (simpleRational)
            {
                // …biegun…
                BigRational root = -factor.Polynomial.Coefficients[1] / factor.Polynomial.Coefficients[0];
                // …dopełnienie…
                UnivariatePolynomial cofactor = denominator.DivideWithRemainder(factor.Polynomial, out UnivariatePolynomial none);
                // …współczynnik…
                BigRational coefficient = term is null ? BigRational.Zero : term.Numerator.LeadingCoefficient;
                // …wartość…
                BigRational value = coefficient / factor.Polynomial.Coefficients[0];
                // …wzór zasłaniania…
                cover.Add(MathNode.EquationOf(
                    new MathNode.Symbol("A", label),
                    new MathNode.Fraction(Number(rest.Evaluate(root)), Number(cofactor.Evaluate(root))),
                    Number(value)));
                // …reszta nieużywana.
                _ = none;
            }
            // …inaczej…
            else
            {
                // …wartość…
                MathNode found = term is null
                    ? new MathNode.Number(BigRational.Zero)
                    : DisplayBuilder.FromPolynomial(term.Numerator.ToPolynomial(variable));
                // …wzór.
                compare.Add(MathNode.EquationOf(
                    new MathNode.Symbol(factor.Polynomial.Degree == 1 ? "A" : "N", label),
                    found));
            }
        }

        // Są zasłonięte…
        if (cover.Count > 0)
        {
            // …krok.
            steps.Add(new SolutionStep(steps.Count + 1, "Zasłanianie dla biegunów pojedynczych", "laplace.pf.cover-up",
                new RichTextBuilder().AddText("Dla pojedynczego bieguna p zasłaniamy jego czynnik w mianowniku i podstawiamy s = p do reszty funkcji: tak wyznaczamy licznik tego ułamka.").Build(),
                cover));
        }

        // Są porównane…
        if (compare.Count > 0)
        {
            // …krok.
            steps.Add(new SolutionStep(steps.Count + 1, "Porównanie współczynników", "laplace.pf.coefficients",
                new RichTextBuilder().AddText("Pozostałe współczynniki (bieguny wielokrotne, czynniki kwadratowe) wyznaczamy z układu równań: sprowadzamy sumę do wspólnego mianownika i porównujemy współczynniki przy kolejnych potęgach s.").Build(),
                compare));
        }

        // Koniec.
        return Finish(function, variable, expansion, steps);
    }

    // Sprawdzenie i rozwiązanie.
    private static Solution Finish(RationalFunction function, Symbol variable, PartialFractions expansion, List<SolutionStep> steps)
    {
        // Suma ułamków równa funkcji.
        bool matches = expansion.ToRationalFunction() == function;
        // Krok sprawdzenia.
        steps.Add(new SolutionStep(steps.Count + 1, "Sprawdzenie", "laplace.pf.check",
            new RichTextBuilder().AddText(matches
                ? "Dodajemy ułamki z powrotem do wspólnego mianownika i otrzymujemy wyjściową funkcję."
                : "Uwaga: suma ułamków nie zgadza się z funkcją wyjściową.").Build(),
            [MathNode.EquationOf(expansion.ToMathNode(), DisplayBuilder.FromRational(expansion.ToRationalFunction()))]));
        // Rozwiązanie.
        return new Solution(
            "Rozkład na ułamki proste",
            "Ułamki proste",
            steps,
            MathNode.EquationOf(DisplayBuilder.FromRational(function), expansion.ToMathNode()),
            verifiedBy: matches ? ["sumowanie ułamków"] : null);
    }

    // Liczba jako wzór.
    private static MathNode Number(BigRational value) => MathNode.FromNumber(value);

    // Nawias.
    private static MathNode Group(MathNode inner) => new MathNode.Group(inner);

    // Czynnik z potęgą jako wzór.
    private static MathNode BaseNode(UnivariatePolynomial polynomial, int power, Symbol variable)
    {
        // Wzór czynnika.
        MathNode inner = DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(variable));
        // Samo s bez nawiasu.
        bool bare = polynomial.Degree == 1 && polynomial.Coefficients[1].IsZero && polynomial.Coefficients[0] == BigRational.One;
        // Nawias albo bez.
        MathNode node = bare ? inner : new MathNode.Group(inner);
        // Z potęgą.
        return power == 1 ? node : new MathNode.Power(node, new MathNode.Number(power));
    }
}
