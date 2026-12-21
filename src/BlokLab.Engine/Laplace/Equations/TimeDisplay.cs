using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Functions of time written as by hand: <c>2te^(−t)</c>, <c>(7/2)e^(−t/3)</c>, <c>e^(−2t)(cos 3t + ⅔ sin 3t)</c>,
/// with parameters <c>(E/R)e^(−Rt/L)</c>, <c>A cos ωt</c>.
/// </summary>
public static class TimeDisplay
{
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>The term without its sign (the magnitude of the coefficient is shown when it is not 1).</summary>
    public static MathNode Magnitude(ParamTimeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        List<MathNode> factors = [.. Shape(term)];
        RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
        if (factors.Count == 0)
        {
            return ParamValue.Node(magnitude);
        }

        MathNode shape = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
        if (ParamValue.IsOne(magnitude))
        {
            return shape;
        }

        return MathNode.ProductOf([ParamValue.Factor(magnitude), .. factors]);
    }

    /// <summary>The term as a part of a sum.</summary>
    public static MathNode.SumTerm Term(ParamTimeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        return new MathNode.SumTerm(ParamValue.IsNegative(term.Coefficient), Magnitude(term));
    }

    /// <summary>The sum of the terms in their order; 0 for none.</summary>
    public static MathNode Sum(IEnumerable<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        List<MathNode.SumTerm> parts = [.. terms.Select(Term)];
        return parts switch
        {
            [] => new MathNode.Number(BigRational.Zero),
            [{ Negative: false } single] => single.Node,
            _ => MathNode.SumOf(parts),
        };
    }

    /// <summary>
    /// The folded form when every term has the same nonzero exponential e^(at) and there are at least two terms:
    /// <c>c·e^(at)(1 + 4t)</c> with c the coefficient of the first term; otherwise null.
    /// </summary>
    public static MathNode? Folded(IReadOnlyList<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        if (terms.Count < 2 || terms[0].Rate.IsZero || terms.Any(t => t.Rate != terms[0].Rate))
        {
            return null;
        }

        RationalFunction factor = terms[0].Coefficient;
        MathNode inner = new MathNode.Group(Sum(terms.Select(t => new ParamTimeTerm(t.Coefficient / factor, t.Power, RationalFunction.Zero, t.Shape, t.Frequency))));
        List<MathNode> factors = [];
        RationalFunction magnitude = ParamValue.Abs(factor);
        if (!ParamValue.IsOne(magnitude))
        {
            factors.Add(ParamValue.Factor(magnitude));
        }

        factors.Add(Exponential(terms[0].Rate));
        factors.Add(inner);
        MathNode product = MathNode.ProductOf(factors);
        return ParamValue.IsNegative(factor) ? MathNode.Negate(product) : product;
    }

    /// <summary>
    /// The form with the shared denominator of the coefficients before a parenthesis (<see cref="ParamValue.SharedDenominator"/>):
    /// <c>1/(a² + ω²)·(ωe^(−at) − ω cos ωt + a sin ωt)</c>; otherwise null.
    /// </summary>
    public static MathNode? Shared(IReadOnlyList<ParamTimeTerm> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        if (ParamValue.SharedDenominator(terms.Select(t => t.Coefficient)) is not { } bottom)
        {
            return null;
        }

        return MathNode.ProductOf(Reciprocal(bottom), new MathNode.Group(Sum(terms.Select(t => t.WithCoefficient(t.Coefficient * bottom)))));
    }

    /// <summary><c>1/(a² + ω²)</c>: one over the value.</summary>
    public static MathNode Reciprocal(RationalFunction value) => new MathNode.Fraction(new MathNode.Number(BigRational.One), ParamValue.Node(value));

    /// <summary><c>e^(pt)</c>: <c>e^(−2t)</c>, <c>e^(−t/3)</c>, <c>e^(−Rt/L)</c>.</summary>
    public static MathNode Exponential(RationalFunction rate) => Exponential(rate, Time);

    /// <summary><c>e^(p·time)</c> for another argument than t, e.g. <c>e^(−2(t − 1))</c>.</summary>
    public static MathNode Exponential(RationalFunction rate, MathNode time)
    {
        ArgumentNullException.ThrowIfNull(rate);
        ArgumentNullException.ThrowIfNull(time);
        if (ParamValue.AsNumber(rate) is { } number)
        {
            return ExactDisplay.Exponential(number, time);
        }

        MathNode exponent = MultipleOfTime(ParamValue.Abs(rate), time);
        return new MathNode.Power(new MathNode.Symbol("e"), ParamValue.IsNegative(rate) ? MathNode.Negate(exponent) : exponent);
    }

    /// <summary><c>sin ωt</c> or <c>cos ωt</c>.</summary>
    public static MathNode Trigonometric(TimeShape shape, RationalFunction frequency) =>
        FunctionOf(shape == TimeShape.Sine ? "sin" : "cos", frequency, Time);

    /// <summary>A function of a multiple of the argument: <c>sin ωt</c>, <c>cosh(2(t − 1))</c>, <c>sinh √2t</c>.</summary>
    public static MathNode FunctionOf(string name, RationalFunction frequency, MathNode time)
    {
        ArgumentNullException.ThrowIfNull(frequency);
        ArgumentNullException.ThrowIfNull(time);
        if (ParamValue.AsNumber(frequency) is { } number)
        {
            return ExactDisplay.FunctionOf(name, number, time);
        }

        return new MathNode.Function(name, MultipleOfTime(frequency, time));
    }

    // a·t for a ≥ 0 written as on paper: ωt, Rt/L, (a + b)t.
    private static MathNode MultipleOfTime(RationalFunction factor, MathNode time)
    {
        if (factor.Denominator == Polynomial.One)
        {
            return ParamValue.Times(factor, time);
        }

        RationalFunction top = RationalFunction.FromPolynomial(factor.Numerator);
        return new MathNode.Fraction(ParamValue.Times(top, time), ParamValue.Node(RationalFunction.FromPolynomial(factor.Denominator)));
    }

    private static IEnumerable<MathNode> Shape(ParamTimeTerm term)
    {
        if (term.Power > 0)
        {
            yield return term.Power == 1 ? Time : new MathNode.Power(Time, new MathNode.Number(term.Power));
        }

        if (!term.Rate.IsZero)
        {
            yield return Exponential(term.Rate);
        }

        if (term.Shape != TimeShape.Plain)
        {
            yield return Trigonometric(term.Shape, term.Frequency);
        }
    }
}
