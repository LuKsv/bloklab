// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Functions of time written as by hand: <c>2te^(−t)</c>, <c>(7/2)e^(−t/3)</c>, <c>e^(−2t)(cos 3t + ⅔ sin 3t)</c>,
/// with parameters <c>(E/R)e^(−Rt/L)</c>, <c>A cos ωt</c>.
/// </summary>
// Wzory funkcji czasu; klasa statyczna.
public static class TimeDisplay
{
    // Symbol t.
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>The term without its sign (the magnitude of the coefficient is shown when it is not 1).</summary>
    // Wyraz bez znaku jako wzór.
    public static MathNode Magnitude(ParamTimeTerm term)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Czynniki kształtu.
        List<MathNode> factors = [.. Shape(term)];
        // Moduł współczynnika.
        RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
        // Bez kształtu…
        if (factors.Count == 0)
        {
            // …sama liczba.
            return ParamValue.Node(magnitude);
        }

        // Kształt.
        MathNode shape = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
        // Współczynnik 1…
        if (ParamValue.IsOne(magnitude))
        {
            // …sam kształt.
            return shape;
        }

        // Współczynnik razy kształt.
        return MathNode.ProductOf([ParamValue.Factor(magnitude), .. factors]);
    }

    /// <summary>The term as a part of a sum.</summary>
    // Wyraz ze znakiem.
    public static MathNode.SumTerm Term(ParamTimeTerm term)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Składnik.
        return new MathNode.SumTerm(ParamValue.IsNegative(term.Coefficient), Magnitude(term));
    }

    /// <summary>The sum of the terms in their order; 0 for none.</summary>
    // Suma wyrazów jako wzór.
    public static MathNode Sum(IEnumerable<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Składniki.
        List<MathNode.SumTerm> parts = [.. terms.Select(Term)];
        // Postać…
        return parts switch
        {
            // …pusta: 0…
            [] => new MathNode.Number(BigRational.Zero),
            // …jeden dodatni…
            [{ Negative: false } single] => single.Node,
            // …suma.
            _ => MathNode.SumOf(parts),
        };
    }

    /// <summary>
    /// The folded form when every term has the same nonzero exponential e^(at) and there are at least two terms:
    /// <c>c·e^(at)(1 + 4t)</c> with c the coefficient of the first term; otherwise null.
    /// </summary>
    // Wspólne e^(at) wyłączone przed nawias albo null.
    public static MathNode? Folded(IReadOnlyList<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Mniej niż dwa albo różne wykładniki…
        if (terms.Count < 2 || terms[0].Rate.IsZero || terms.Any(t => t.Rate != terms[0].Rate))
        {
            // …null.
            return null;
        }

        // Wspólny współczynnik.
        RationalFunction factor = terms[0].Coefficient;
        // Nawias.
        MathNode inner = new MathNode.Group(Sum(terms.Select(t => new ParamTimeTerm(t.Coefficient / factor, t.Power, RationalFunction.Zero, t.Shape, t.Frequency))));
        // Czynniki.
        List<MathNode> factors = [];
        // Moduł.
        RationalFunction magnitude = ParamValue.Abs(factor);
        // Nie 1…
        if (!ParamValue.IsOne(magnitude))
        {
            // …dodajemy.
            factors.Add(ParamValue.Factor(magnitude));
        }

        // e^(at).
        factors.Add(Exponential(terms[0].Rate));
        // Nawias.
        factors.Add(inner);
        // Iloczyn.
        MathNode product = MathNode.ProductOf(factors);
        // Ze znakiem.
        return ParamValue.IsNegative(factor) ? MathNode.Negate(product) : product;
    }

    /// <summary>
    /// The form with the shared denominator of the coefficients before a parenthesis (<see cref="ParamValue.SharedDenominator"/>):
    /// <c>1/(a² + ω²)·(ωe^(−at) − ω cos ωt + a sin ωt)</c>; otherwise null.
    /// </summary>
    // Wspólny mianownik wyłączony przed nawias albo null.
    public static MathNode? Shared(IReadOnlyList<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Brak wspólnego…
        if (ParamValue.SharedDenominator(terms.Select(t => t.Coefficient)) is not { } bottom)
        {
            // …null.
            return null;
        }

        // 1/m·(…).
        return MathNode.ProductOf(Reciprocal(bottom), new MathNode.Group(Sum(terms.Select(t => t.WithCoefficient(t.Coefficient * bottom)))));
    }

    /// <summary><c>1/(a² + ω²)</c>: one over the value.</summary>
    // 1/wartość.
    public static MathNode Reciprocal(RationalFunction value) => new MathNode.Fraction(new MathNode.Number(BigRational.One), ParamValue.Node(value));

    /// <summary><c>e^(pt)</c>: <c>e^(−2t)</c>, <c>e^(−t/3)</c>, <c>e^(−Rt/L)</c>.</summary>
    // e^(at) dla t.
    public static MathNode Exponential(RationalFunction rate) => Exponential(rate, Time);

    /// <summary><c>e^(p·time)</c> for another argument than t, e.g. <c>e^(−2(t − 1))</c>.</summary>
    // e^(at) dla dowolnego argumentu.
    public static MathNode Exponential(RationalFunction rate, MathNode time)
    {
        // Wykładnik nie null.
        ArgumentNullException.ThrowIfNull(rate);
        // Argument nie null.
        ArgumentNullException.ThrowIfNull(time);
        // Liczba…
        if (ParamValue.AsNumber(rate) is { } number)
        {
            // …wzór dokładny.
            return ExactDisplay.Exponential(number, time);
        }

        // a·t.
        MathNode exponent = MultipleOfTime(ParamValue.Abs(rate), time);
        // e^(±a·t).
        return new MathNode.Power(new MathNode.Symbol("e"), ParamValue.IsNegative(rate) ? MathNode.Negate(exponent) : exponent);
    }

    /// <summary><c>sin ωt</c> or <c>cos ωt</c>.</summary>
    // sin ωt albo cos ωt.
    public static MathNode Trigonometric(TimeShape shape, RationalFunction frequency) =>
        FunctionOf(shape == TimeShape.Sine ? "sin" : "cos", frequency, Time);

    /// <summary>A function of a multiple of the argument: <c>sin ωt</c>, <c>cosh(2(t − 1))</c>, <c>sinh √2t</c>.</summary>
    // Funkcja z argumentem ω·t.
    public static MathNode FunctionOf(string name, RationalFunction frequency, MathNode time)
    {
        // ω nie null.
        ArgumentNullException.ThrowIfNull(frequency);
        // Argument nie null.
        ArgumentNullException.ThrowIfNull(time);
        // Liczba…
        if (ParamValue.AsNumber(frequency) is { } number)
        {
            // …wzór dokładny.
            return ExactDisplay.FunctionOf(name, number, time);
        }

        // Z parametrami.
        return new MathNode.Function(name, MultipleOfTime(frequency, time));
    }

    // a·t for a ≥ 0 written as on paper: ωt, Rt/L, (a + b)t.
    private static MathNode MultipleOfTime(RationalFunction factor, MathNode time)
    {
        // Bez mianownika…
        if (factor.Denominator == Polynomial.One)
        {
            // …a·t.
            return ParamValue.Times(factor, time);
        }

        // Licznik.
        RationalFunction top = RationalFunction.FromPolynomial(factor.Numerator);
        // Ułamek.
        return new MathNode.Fraction(ParamValue.Times(top, time), ParamValue.Node(RationalFunction.FromPolynomial(factor.Denominator)));
    }

    // Czynniki kształtu: tⁿ, e^(at), sin/cos.
    private static IEnumerable<MathNode> Shape(ParamTimeTerm term)
    {
        // Potęga t…
        if (term.Power > 0)
        {
            // …t albo tⁿ.
            yield return term.Power == 1 ? Time : new MathNode.Power(Time, new MathNode.Number(term.Power));
        }

        // Wykładnicza…
        if (!term.Rate.IsZero)
        {
            // …e^(at).
            yield return Exponential(term.Rate);
        }

        // Trygonometryczna…
        if (term.Shape != TimeShape.Plain)
        {
            // …sin albo cos.
            yield return Trigonometric(term.Shape, term.Frequency);
        }
    }
}
