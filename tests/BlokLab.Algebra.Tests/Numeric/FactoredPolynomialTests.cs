using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests.Numeric;

public class FactoredPolynomialTests
{
    private static UnivariatePolynomial P(params BigRational[] coefficients) => UnivariatePolynomial.FromCoefficients(coefficients);

    private static string Show(UnivariatePolynomial polynomial) =>
        UnicodeFormatter.Format(FactoredPolynomial.Of(polynomial).ToMathNode(Symbol.S));

    [Theory]
    [InlineData("s(s + 1)(s + 2)", 1, 3, 2, 0)]
    [InlineData("(s + 1)²(s² + 2s + 5)", 1, 4, 10, 12, 5)]
    [InlineData("(s + 1)³", 1, 3, 3, 1)]
    [InlineData("s² + 1", 1, 0, 1)]
    [InlineData("(s − 1)(s + 1)(s² + 1)", 1, 0, 0, 0, -1)]
    [InlineData("s", 1, 0)]
    [InlineData("7", 7)]
    [InlineData("2(s − 4)(s + 3)", 2, -2, -24)]
    [InlineData("−(s + 1)", -1, -1)]
    [InlineData("s²", 1, 0, 0)]
    public void Display_ReadsLikeOnTheBlackboard(string expected, params int[] coefficients)
    {
        string shown = Show(P([.. coefficients.Select(c => (BigRational)c)]));

        // Different formatters write the same product with and without small differences in spacing; compare without spaces.
        Assert.Equal(expected.Replace(" ", string.Empty), shown.Replace(" ", string.Empty), ignoreCase: false);
    }

    [Fact]
    public void Expand_GivesTheOriginalPolynomial_ForManyCases()
    {
        UnivariatePolynomial[] cases =
        [
            P(1, 3, 2, 0), P(1, 4, 10, 12, 5), P(2, 5, -3, 0), P(6, 5, -4, -3), P(1, 0, -2), P(1, 0, 0, -2), P(3, 0, 78, 0, 723, 0, 2808, 0, 3888),
            P(new BigRational(1, 2), new BigRational(1, 3), new BigRational(1, 6)), P(-4, 8, -4), P(5),
        ];

        foreach (UnivariatePolynomial polynomial in cases)
        {
            Assert.Equal(polynomial, FactoredPolynomial.Of(polynomial).Expand());
        }
    }

    [Fact]
    public void LinearFactorsFirst_LargerRootFirst_ThenByDegree()
    {
        FactoredPolynomial factored = FactoredPolynomial.Of(P(1, 3, 2, 0) * P(1, 0, 1));

        Assert.Equal(
            ["s", "s + 1", "s + 2", "s^2 + 1"],
            factored.Factors.Select(f => f.Polynomial.ToString().Replace("x", "s")));
    }

    [Fact]
    public void RationalRootGivesAnIntegerFactor_AndTheConstantTakesTheRest()
    {
        // 2s - 1 has the root 1/2: the factor is 2s - 1 and the constant is 1.
        FactoredPolynomial half = FactoredPolynomial.Of(P(2, -1));
        Assert.Equal(BigRational.One, half.Constant);
        Assert.Equal(P(2, -1), half.Factors[0].Polynomial);

        // 4s - 2 = 2 (2s - 1)
        FactoredPolynomial twice = FactoredPolynomial.Of(P(4, -2));
        Assert.Equal(new BigRational(2), twice.Constant);
    }

    [Fact]
    public void ZeroPolynomial_IsAnError()
    {
        Assert.Throws<ArgumentException>(() => FactoredPolynomial.Of(UnivariatePolynomial.Zero));
    }

    [Fact]
    public void RemainderWithoutRationalRoots_StaysOneFactorWithItsPower()
    {
        // (s² + 2)³ has no rational roots at all.
        FactoredPolynomial factored = FactoredPolynomial.Of(P(1, 0, 2).Pow(3));

        PolynomialFactor only = Assert.Single(factored.Factors);
        Assert.Equal(P(1, 0, 2), only.Polynomial);
        Assert.Equal(3, only.Power);
    }
}
