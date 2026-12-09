using System.Numerics;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests.Numeric;

public class UnivariatePolynomialTests
{
    private static readonly Symbol S = new("s");

    private static UnivariatePolynomial P(params BigRational[] coefficients) => UnivariatePolynomial.FromCoefficients(coefficients);

    [Fact]
    public void FromCoefficients_DropsLeadingZerosAndZeroIsEmpty()
    {
        Assert.Equal(2, P(0, 0, 1, 2, 3).Degree);
        Assert.True(P(0, 0).IsZero);
        Assert.Equal(-1, UnivariatePolynomial.Zero.Degree);
        Assert.Equal(P(1, 2), P(0, 1, 2));
    }

    [Fact]
    public void FromPolynomial_ReadsCoefficientsAndGapsAndRoundTrips()
    {
        Polynomial s = Polynomial.Of(S);
        Polynomial source = (s.Pow(3) * 2) - (s * 5) + 7;

        UnivariatePolynomial dense = UnivariatePolynomial.FromPolynomial(source, S);

        Assert.Equal([2, 0, -5, 7], dense.Coefficients.Select(c => (int)c.Numerator));
        Assert.Equal(source, dense.ToPolynomial(S));
        Assert.Equal(UnivariatePolynomial.Zero, UnivariatePolynomial.FromPolynomial(Polynomial.Zero, S));
        Assert.Equal(Polynomial.Zero, UnivariatePolynomial.Zero.ToPolynomial(S));
    }

    [Fact]
    public void FromPolynomial_OtherSymbol_Throws()
    {
        Polynomial mixed = Polynomial.Of(S) * Polynomial.Of(new Symbol("K"));

        Assert.Throws<ArgumentException>(() => UnivariatePolynomial.FromPolynomial(mixed, S));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 3)]
    [InlineData(-3, 1)]
    public void Horner_GivesTheExactValue(int numerator, int denominator)
    {
        // 2x^3 - 5x + 7 at x = n/d is (2n^3 - 5n d^2 + 7 d^3) / d^3
        BigRational x = new(numerator, denominator);
        BigRational expected = new(
            (2 * BigInteger.Pow(numerator, 3)) - (5 * numerator * BigInteger.Pow(denominator, 2)) + (7 * BigInteger.Pow(denominator, 3)),
            BigInteger.Pow(denominator, 3));

        Assert.Equal(expected, P(2, 0, -5, 7).Evaluate(x));
    }

    [Fact]
    public void Horner_OfZeroAndConstant()
    {
        Assert.Equal(BigRational.Zero, UnivariatePolynomial.Zero.Evaluate(new BigRational(5)));
        Assert.Equal(new BigRational(4), P(4).Evaluate(new BigRational(100)));
    }

    [Fact]
    public void Horner_Complex_MatchesTheKnownValues()
    {
        // s^2 + 2s + 5 vanishes at -1 ± 2j.
        UnivariatePolynomial p = P(1, 2, 5);

        Assert.True(Complex.Abs(p.Evaluate(new Complex(-1, 2))) < 1e-12);
        Assert.True(Complex.Abs(p.Evaluate(new Complex(-1, -2))) < 1e-12);
        Assert.Equal(new Complex(4, 0), P(1, 0, 0).Evaluate(new Complex(0, 2)) * -1);
        Assert.Equal(new Complex(-2, 4), P(1, 0, 1).Evaluate(new Complex(1, 2)));
    }

    [Fact]
    public void Derivative_OfPowersConstantsAndZero()
    {
        Assert.Equal(P(6, 0, -5), P(2, 0, -5, 7).Derivative());
        Assert.Equal(UnivariatePolynomial.Zero, P(7).Derivative());
        Assert.Equal(UnivariatePolynomial.Zero, UnivariatePolynomial.Zero.Derivative());
        Assert.Equal(P(3), P(3, 9).Derivative());
        Assert.Equal(P(new BigRational(3, 2), 1), P(new BigRational(3, 4), 1, 5).Derivative());
    }

    [Fact]
    public void Derivative_ValueMatchesTheDifferenceQuotientOfPolynomialsExactly()
    {
        // (p(x+h) - p(x)) / h - p'(x) = O(h): for p = x^3 it is 3xh + h^2 exactly.
        UnivariatePolynomial p = P(1, 0, 0, 0);
        BigRational x = new(2, 3);
        BigRational h = new(1, 1000);

        BigRational quotient = (p.Evaluate(x + h) - p.Evaluate(x)) / h;

        Assert.Equal((3 * x * h) + (h * h), quotient - p.Derivative().Evaluate(x));
    }

    [Fact]
    public void ToIntegerCoefficients_ClearsDenominatorsAndCommonFactor()
    {
        // 1/2 s^2 + 1/3 s + 1/6 = 1/6 (3 s^2 + 2 s + 1)
        UnivariatePolynomial p = P(new BigRational(1, 2), new BigRational(1, 3), new BigRational(1, 6));

        var integers = p.ToIntegerCoefficients(out BigRational factor);

        Assert.Equal([3, 2, 1], integers.Select(c => (int)c));
        Assert.Equal(new BigRational(1, 6), factor);
    }

    [Fact]
    public void ToIntegerCoefficients_KeepsTheSignAndPullsOutTheContent()
    {
        var integers = P(-4, 6, -10).ToIntegerCoefficients(out BigRational factor);

        Assert.Equal([-2, 3, -5], integers.Select(c => (int)c));
        Assert.Equal(new BigRational(2), factor);
        Assert.Empty(UnivariatePolynomial.Zero.ToIntegerCoefficients(out BigRational one));
        Assert.Equal(BigRational.One, one);
    }

    [Fact]
    public void ToString_WritesReadablePolynomials()
    {
        Assert.Equal("2x^3 - 5x + 7", P(2, 0, -5, 7).ToString());
        Assert.Equal("-x^2 + x", P(-1, 1, 0).ToString());
        Assert.Equal("0", UnivariatePolynomial.Zero.ToString());
    }

    [Fact]
    public void EqualPolynomials_HaveEqualHashCodes()
    {
        Assert.Equal(P(1, 2).GetHashCode(), P(0, 1, 2).GetHashCode());
        Assert.True(P(1, 2) == P(1, 2));
        Assert.True(P(1, 2) != P(1, 3));
    }
}
