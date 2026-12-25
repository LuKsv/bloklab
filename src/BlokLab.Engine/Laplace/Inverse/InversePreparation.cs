// Kolekcje niezmienne, atrybuty null; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The first steps of an inverse transform as on paper (LTR-010): the common factor cancelled, an improper fraction divided
/// (the whole part gives δ, δ′), the constant and the leading coefficients taken out (2/(s²(3s + 1)) = (2/3)·1/(s²(s + 1/3)))
/// and the denominator factored with Δ for the quadratic factors (LAL-003, LAL-004). The choice of the method is LTR-022.
/// </summary>
// Przygotowanie funkcji do odwrócenia: skrócenie, część całkowita, stała, rozkład; klasa statyczna.
public static class InversePreparation
{
    // s.
    private static readonly MathNode S = new MathNode.Symbol("s");

    /// <summary>Prepares F(s); false with a Polish message when F has parameters (only numbers are factored exactly here).</summary>
    // Przygotowuje funkcję.
    public static bool TryPrepare(RationalFunction function, [NotNullWhen(true)] out PreparedInverse? prepared, [NotNullWhen(false)] out string? message)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Licznik i mianownik.
        return TryPrepare(function.Numerator, function.Denominator, out prepared, out message);
    }

    /// <summary>Prepares F(s) = numerator/denominator as written (not yet reduced, so a common factor is shown cancelled).</summary>
    // Przygotowuje z licznika i mianownika.
    public static bool TryPrepare(Polynomial top, Polynomial bottom, [NotNullWhen(true)] out PreparedInverse? prepared, [NotNullWhen(false)] out string? message)
    {
        // Licznik nie null.
        ArgumentNullException.ThrowIfNull(top);
        // Mianownik nie null.
        ArgumentNullException.ThrowIfNull(bottom);
        // Na razie brak.
        prepared = null;
        // Parametry…
        if (top.Variables.Concat(bottom.Variables).Any(symbol => symbol != Symbol.S))
        {
            // …komunikat…
            message = "Przygotowanie do transformaty odwrotnej działa na funkcjach zmiennej s z liczbami; parametry podstaw liczbami.";
            // …porażka.
            return false;
        }

        // Mianownik zero…
        if (bottom.IsZero)
        {
            // …komunikat…
            message = "Mianownik F(s) jest równy zero. Popraw funkcję.";
            // …porażka.
            return false;
        }

        // Bez komunikatu.
        message = null;
        // Funkcja.
        RationalFunction function = RationalFunction.FromPolynomial(top) / RationalFunction.FromPolynomial(bottom);
        // Licznik.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(top, Symbol.S);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(bottom, Symbol.S);
        // Kroki:
        var steps = new List<SolutionStep>
        {
            // …funkcja.
            Step(1, "Funkcja do odwrócenia", "laplace.inverse.function", "Szukamy oryginału f(t) = ℒ⁻¹[F(s)]. Najpierw porządkujemy funkcję: ułamek właściwy, wspólne czynniki, stała przed ułamkiem, rozkład mianownika.",
                MathNode.EquationOf(Name(), Fraction(numerator, denominator))),
        };

        // A common factor (rare: RationalFunction is kept reduced, so this shows only for a factor written twice).
        UnivariatePolynomial common = UnivariatePolynomial.Gcd(numerator, denominator).Monic();
        // Jest wspólny czynnik…
        if (common.Degree > 0)
        {
            // …licznik…
            UnivariatePolynomial reducedTop = numerator.DivideWithRemainder(common, out _);
            // …mianownik…
            UnivariatePolynomial reducedBottom = denominator.DivideWithRemainder(common, out _);
            // …krok…
            steps.Add(Step(steps.Count + 1, "Skrócenie wspólnego czynnika", "laplace.inverse.cancel", "Licznik i mianownik mają wspólny czynnik, więc go skracamy.",
                MathNode.EquationOf(Fraction(numerator, denominator), Fraction(reducedTop, reducedBottom))));
            // …dalej skrócone.
            (numerator, denominator) = (reducedTop, reducedBottom);
        }

        // Część całkowita.
        UnivariatePolynomial whole = UnivariatePolynomial.Zero;
        // Funkcja niewłaściwa…
        if (numerator.Degree >= denominator.Degree && !numerator.IsZero)
        {
            // …dzielenie…
            whole = numerator.DivideWithRemainder(denominator, out UnivariatePolynomial rest);
            // …krok…
            steps.Add(Step(steps.Count + 1, "Część całkowita", "laplace.inverse.whole",
                "Stopień licznika nie jest mniejszy od stopnia mianownika, więc dzielimy wielomiany. Część całkowita daje impulsy: ℒ⁻¹[c] = c·δ(t) (T1), ℒ⁻¹[c·s] = c·δ′(t); takie składniki występują rzadko, zwykle przy idealnym różniczkowaniu.",
                MathNode.EquationOf(Fraction(numerator, denominator), MathNode.SumOf(MathNode.Plus(Polynomial(whole)), MathNode.Plus(Fraction(rest, denominator))))));
            // …reszta.
            numerator = rest;
        }

        // Impulsy z części całkowitej.
        TimeExpr impulses = TimeExpr.Of(whole.Coefficients.Select((c, i) => new TimeImpulse(RationalFunction.Constant(c), whole.Degree - i)));
        // Stała.
        BigRational constant = numerator.IsZero ? BigRational.Zero : numerator.LeadingCoefficient / denominator.LeadingCoefficient;
        // Licznik unormowany.
        UnivariatePolynomial monicTop = numerator.Monic();
        // Mianownik unormowany.
        UnivariatePolynomial monicBottom = denominator.Monic();
        // Jest stała do wyciągnięcia…
        if (!numerator.IsZero && (constant != BigRational.One || denominator.LeadingCoefficient != BigRational.One))
        {
            // …krok.
            steps.Add(Step(steps.Count + 1, "Stała przed ułamkiem", "laplace.inverse.constant",
                "Wyciągamy przed ułamek stałą i współczynniki przy najwyższych potęgach s, żeby czynniki mianownika miały postać (s − sₖ); stała przechodzi przed ℒ⁻¹.",
                MathNode.EquationOf(Fraction(numerator, denominator), MathNode.ProductOf(MathNode.FromNumber(constant), Fraction(monicTop, monicBottom)))));
        }

        // Rozkład mianownika.
        ExactFactorization factored = ExactFactorization.Of(monicBottom);
        // Jest co rozkładać…
        if (monicBottom.Degree > 0 && !numerator.IsZero)
        {
            // …wyróżniki…
            List<string> discriminants = [.. factored.Factors.Where(f => f.Polynomial.Degree == 2).Select(f => Discriminant(f))];
            // …opis…
            string text = "Mianownik rozkładamy na czynniki; każdy czynnik daje biegun F(s) (z krotnością równą potędze)."
                + (discriminants.Count == 0 ? string.Empty : " Dla trójmianów liczymy wyróżnik: " + string.Join("; ", discriminants) + ".");
            // …krok.
            steps.Add(Step(steps.Count + 1, "Rozkład mianownika", "laplace.inverse.denominator", text,
                MathNode.EquationOf(Polynomial(monicBottom), factored.ToMathNode(Symbol.S))));
        }

        // Wynik.
        prepared = new PreparedInverse(function, common.Degree > 0 ? common : UnivariatePolynomial.FromCoefficients([BigRational.One]), whole, impulses, constant, numerator.IsZero ? numerator : monicTop, factored, [.. steps]);
        // Sukces.
        return true;
    }

    // Opis wyróżnika.
    private static string Discriminant(ExactFactor factor)
    {
        // Pierwiastki.
        QuadraticRoots roots = QuadraticRoots.Of(factor.Polynomial);
        // Rodzaj…
        string kind = factor.Kind switch
        {
            // …zespolone…
            ExactFactorKind.ComplexPair => "Δ < 0, pierwiastki zespolone sprzężone",
            // …niewymierne…
            ExactFactorKind.IrrationalRealRoots => "Δ > 0, dwa pierwiastki rzeczywiste niewymierne",
            // …rzeczywiste.
            _ => "pierwiastki rzeczywiste",
        };
        // Opis.
        return $"{roots.DiscriminantStep} ({kind})";
    }

    // F(s).
    private static MathNode Name() => MathNode.RowOf(new MathNode.Symbol("F"), new MathNode.Group(S));

    // Wielomian jako wzór.
    private static MathNode Polynomial(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    // Ułamek.
    private static MathNode Fraction(UnivariatePolynomial top, UnivariatePolynomial bottom) =>
        bottom.Degree == 0 && bottom.LeadingCoefficient == BigRational.One ? Polynomial(top) : new MathNode.Fraction(Polynomial(top), Polynomial(bottom));

    // Krok z jednym wzorem.
    private static SolutionStep Step(int number, string title, string rule, string text, MathNode formula) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), [formula]);
}
