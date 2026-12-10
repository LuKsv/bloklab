using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// A fraction of polynomials in <c>s</c> that is deliberately not reduced, so that a factor that cancels between
/// blocks stays visible. Sums use the least common denominator, so a shared denominator is not a "cancellation".
/// </summary>
internal readonly record struct UnreducedFraction(UnivariatePolynomial Numerator, UnivariatePolynomial Denominator)
{
    private static readonly UnivariatePolynomial One = UnivariatePolynomial.FromCoefficients([BigRational.One]);

    public static UnreducedFraction Constant(BigRational value) => new(UnivariatePolynomial.FromCoefficients([value]), One);

    public static UnreducedFraction Of(RationalFunction function) => new(
        UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S),
        UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S));

    public UnreducedFraction Times(UnreducedFraction other) => new(Numerator * other.Numerator, Denominator * other.Denominator);

    public UnreducedFraction Plus(UnreducedFraction other)
    {
        UnivariatePolynomial common = Lcm(Denominator, other.Denominator);
        UnivariatePolynomial left = Numerator * common.DivideWithRemainder(Denominator, out _);
        UnivariatePolynomial right = other.Numerator * common.DivideWithRemainder(other.Denominator, out _);
        return new UnreducedFraction(left - (right * new BigRational(-1)), common);
    }

    public static UnivariatePolynomial Lcm(UnivariatePolynomial a, UnivariatePolynomial b)
    {
        UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(a, b);
        return (a * b).DivideWithRemainder(gcd, out _);
    }

    /// <summary>The polynomial with every block symbol replaced by its value (unreduced); null when a symbol has no value.</summary>
    public static UnreducedFraction? Evaluate(Polynomial polynomial, IReadOnlyDictionary<Symbol, UnreducedFraction> values)
    {
        UnreducedFraction total = Constant(BigRational.Zero);
        foreach ((Monomial monomial, BigRational coefficient) in polynomial.Terms)
        {
            UnreducedFraction term = Constant(coefficient);
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                if (!values.TryGetValue(symbol, out UnreducedFraction value))
                {
                    return null;
                }

                for (int i = 0; i < exponent; i++)
                {
                    term = term.Times(value);
                }
            }

            total = total.Plus(term);
        }

        return total;
    }
}
