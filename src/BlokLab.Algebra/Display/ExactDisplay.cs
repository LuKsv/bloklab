using System.Numerics;

namespace BlokLab.Algebra.Display;

/// <summary>
/// Display trees of exact numbers and of the usual functions of time in the school form (LAL-009): √2/2 instead of 1/√2,
/// (4 + 3√2)/2 over one bar, the minus before the fraction bar, and no coefficients 1 and −1 (e^(−t), not 1·e^(−1·t)).
/// </summary>
public static class ExactDisplay
{
    /// <summary>
    /// The number a + b√d as a display tree: a common denominator under one bar (<c>(4 + 3√2)/2</c>), the coefficient 1 of the root
    /// left out (<c>√2/2</c>), a minus in front of the bar when every part is negative (<c>−(1 + √3)/2</c>).
    /// </summary>
    public static MathNode FromSurd(QuadraticSurd value)
    {
        if (value.IsRational)
        {
            return MathNode.FromNumber(value.Rational);
        }

        BigRational a = value.Rational;
        BigRational b = value.Irrational;
        BigInteger common = Lcm(a.Denominator, b.Denominator);
        BigInteger rational = a.Numerator * (common / a.Denominator);
        BigInteger coefficient = b.Numerator * (common / b.Denominator);
        bool negative = rational.Sign <= 0 && coefficient.Sign < 0;
        if (negative)
        {
            rational = -rational;
            coefficient = -coefficient;
        }

        MathNode root = new MathNode.Root(new MathNode.Number(new BigRational(value.Radicand)));
        MathNode irrational = BigInteger.Abs(coefficient).IsOne ? root : MathNode.ProductOf(new MathNode.Number(new BigRational(BigInteger.Abs(coefficient))), root);
        List<MathNode.SumTerm> terms = [];
        if (!rational.IsZero)
        {
            terms.Add(new MathNode.SumTerm(rational.Sign < 0, new MathNode.Number(new BigRational(BigInteger.Abs(rational)))));
        }

        terms.Add(new MathNode.SumTerm(coefficient.Sign < 0, irrational));
        MathNode top = terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
        MathNode result = common.IsOne ? top : new MathNode.Fraction(top, new MathNode.Number(new BigRational(common)));
        return negative ? MathNode.Negate(result) : result;
    }

    /// <summary>The complex number re + im·j: <c>−2 + 3j</c>, <c>−1 + j√2</c>, <c>j/2</c>; zero parts are left out.</summary>
    public static MathNode FromComplex(ExactComplex value)
    {
        MathNode j = new MathNode.Symbol("j");
        List<MathNode.SumTerm> terms = [];
        if (!value.Real.IsZero || value.Imaginary.IsZero)
        {
            MathNode real = FromSurd(value.Real);
            if (real is MathNode.Sum parts)
            {
                terms.AddRange(parts.Terms);
            }
            else
            {
                terms.Add(new MathNode.SumTerm(false, real));
            }
        }

        if (!value.Imaginary.IsZero)
        {
            bool negative = value.Imaginary.Sign < 0;
            QuadraticSurd magnitude = negative ? -value.Imaginary : value.Imaginary;
            MathNode imaginary = magnitude.IsRational
                ? CoefficientTimes(magnitude.Rational, j)
                : MathNode.ProductOf(j, magnitude.Rational.IsZero && magnitude.Irrational.Denominator.IsOne && magnitude.Irrational.Numerator.IsOne
                    ? FromSurd(magnitude)
                    : Grouped(FromSurd(magnitude)));
            terms.Add(new MathNode.SumTerm(negative, imaginary));
        }

        return terms is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    /// <summary>
    /// <paramref name="coefficient"/> times <paramref name="factor"/> without the coefficients 1 and −1: <c>t</c>, <c>−t</c>, <c>2t</c>, <c>−t/3</c>, <c>2t/3</c>.
    /// </summary>
    public static MathNode CoefficientTimes(BigRational coefficient, MathNode factor)
    {
        ArgumentNullException.ThrowIfNull(factor);
        if (coefficient.IsZero)
        {
            return new MathNode.Number(BigRational.Zero);
        }

        BigRational magnitude = coefficient.Abs();
        BigInteger numerator = magnitude.Numerator;
        MathNode top = numerator.IsOne ? factor : MathNode.ProductOf(new MathNode.Number(new BigRational(numerator)), factor);
        MathNode result = magnitude.Denominator.IsOne ? top : new MathNode.Fraction(top, new MathNode.Number(new BigRational(magnitude.Denominator)));
        return coefficient.Sign < 0 ? MathNode.Negate(result) : result;
    }

    /// <summary>The exponential e^(rate·variable) as written by hand: <c>e^(−t)</c>, <c>e^(−t/3)</c>, <c>e^(−2t)</c>, <c>e^(3t)</c>.</summary>
    public static MathNode Exponential(BigRational rate, MathNode variable) =>
        new MathNode.Power(new MathNode.Symbol("e"), CoefficientTimes(rate, variable));

    /// <summary>A function of a multiple of the variable: <c>sin(3t)</c>, <c>cos(t)</c>, <c>sin(2t/3)</c>.</summary>
    public static MathNode FunctionOf(string name, BigRational frequency, MathNode variable) =>
        new MathNode.Function(name, CoefficientTimes(frequency, variable));

    private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

    private static BigInteger Lcm(BigInteger x, BigInteger y) => x / BigInteger.GreatestCommonDivisor(x, y) * y;
}
