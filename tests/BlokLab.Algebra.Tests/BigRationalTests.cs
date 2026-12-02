using System.Globalization;
using System.Numerics;

namespace BlokLab.Algebra.Tests;

public class BigRationalTests
{
    [Theory]
    [InlineData(2, 4, 1, 2)]
    [InlineData(3, -6, -1, 2)]
    [InlineData(-3, 6, -1, 2)]
    [InlineData(-4, -8, 1, 2)]
    [InlineData(0, 5, 0, 1)]
    [InlineData(0, -5, 0, 1)]
    [InlineData(6, 3, 2, 1)]
    [InlineData(7, 1, 7, 1)]
    [InlineData(-7, -1, 7, 1)]
    public void Constructor_AnyFraction_ReducesToLowestTermsWithPositiveDenominator(
        long numerator, long denominator, long expectedNumerator, long expectedDenominator)
    {
        var value = new BigRational(numerator, denominator);

        Assert.Equal(new BigInteger(expectedNumerator), value.Numerator);
        Assert.Equal(new BigInteger(expectedDenominator), value.Denominator);
    }

    [Fact]
    public void Constructor_HugeNumbers_ReducesByCommonFactor()
    {
        BigInteger common = BigInteger.Pow(2, 200) * BigInteger.Pow(7, 50);

        var value = new BigRational(3 * common, -5 * common);

        Assert.Equal(new BigInteger(-3), value.Numerator);
        Assert.Equal(new BigInteger(5), value.Denominator);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ZeroDenominator_ThrowsArgumentException(long numerator)
    {
        var exception = Assert.Throws<ArgumentException>(() => new BigRational(numerator, BigInteger.Zero));

        Assert.Equal("denominator", exception.ParamName);
    }

    [Fact]
    public void Default_IsZeroOverOne()
    {
        BigRational value = default;

        Assert.Equal(BigRational.Zero, value);
        Assert.Equal(new BigRational(0, 7), value);
        Assert.True(value.IsZero);
        Assert.True(value.IsInteger);
        Assert.Equal(BigInteger.One, value.Denominator);
        Assert.Equal(new BigRational(0, 7).GetHashCode(), value.GetHashCode());
        Assert.Equal("0", value.ToString());
    }

    [Fact]
    public void ZeroAndOne_HaveExpectedValues()
    {
        Assert.Equal(new BigRational(0, 1), BigRational.Zero);
        Assert.Equal(new BigRational(5, 5), BigRational.One);
        Assert.Equal(BigInteger.One, BigRational.One.Numerator);
        Assert.Equal(BigInteger.One, BigRational.One.Denominator);
    }

    [Fact]
    public void Equality_EquivalentFractions_AreEqualWithEqualHash()
    {
        var half = new BigRational(1, 2);
        var twoQuarters = new BigRational(2, 4);

        Assert.Equal(half, twoQuarters);
        Assert.True(half == twoQuarters);
        Assert.False(half != twoQuarters);
        Assert.True(half.Equals((object)twoQuarters));
        Assert.Equal(half.GetHashCode(), twoQuarters.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentValues_AreNotEqual()
    {
        var half = new BigRational(1, 2);

        Assert.NotEqual(half, new BigRational(-1, 2));
        Assert.NotEqual(half, new BigRational(1, 3));
        Assert.True(half != new BigRational(2, 1));
        Assert.False(half.Equals((object)"1/2"));
        Assert.False(half.Equals(null));
    }

    [Fact]
    public void Equality_InHashSet_CollapsesEquivalentFractions()
    {
        var set = new HashSet<BigRational> { new(1, 2), new(2, 4), new(-3, -6), new(1, 3) };

        Assert.Equal(2, set.Count);
    }

    [Fact]
    public void ImplicitConversion_Int_IsExact()
    {
        BigRational value = -42;

        Assert.Equal(new BigInteger(-42), value.Numerator);
        Assert.Equal(BigInteger.One, value.Denominator);
    }

    [Fact]
    public void ImplicitConversion_IntMinValue_IsExact()
    {
        BigRational value = int.MinValue;

        Assert.Equal(new BigInteger(int.MinValue), value.Numerator);
    }

    [Fact]
    public void ImplicitConversion_LongExtremes_AreExact()
    {
        BigRational min = long.MinValue;
        BigRational max = long.MaxValue;

        Assert.Equal(new BigInteger(long.MinValue), min.Numerator);
        Assert.Equal(new BigInteger(long.MaxValue), max.Numerator);
        Assert.True(min.IsInteger);
    }

    [Fact]
    public void ImplicitConversion_BigInteger_IsExact()
    {
        BigInteger huge = BigInteger.Pow(10, 100) + 1;

        BigRational value = huge;

        Assert.Equal(huge, value.Numerator);
        Assert.Equal(BigInteger.One, value.Denominator);
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(4, 2, true)]
    [InlineData(-9, 3, true)]
    [InlineData(1, 2, false)]
    [InlineData(-5, 3, false)]
    public void IsInteger_ReflectsReducedDenominator(long numerator, long denominator, bool expected)
    {
        Assert.Equal(expected, new BigRational(numerator, denominator).IsInteger);
    }

    [Theory]
    [InlineData(0, 3, true)]
    [InlineData(1, 3, false)]
    [InlineData(-1, 3, false)]
    public void IsZero_OnlyForZero(long numerator, long denominator, bool expected)
    {
        Assert.Equal(expected, new BigRational(numerator, denominator).IsZero);
    }

    [Theory]
    [InlineData(3, 1, "3")]
    [InlineData(-2, 5, "-2/5")]
    [InlineData(2, -5, "-2/5")]
    [InlineData(4, 8, "1/2")]
    [InlineData(0, 9, "0")]
    [InlineData(-12, 4, "-3")]
    public void ToString_ReducedValue_UsesPlainNotation(long numerator, long denominator, string expected)
    {
        Assert.Equal(expected, new BigRational(numerator, denominator).ToString());
    }

    [Fact]
    public void ToString_CultureWithUnicodeMinus_StillUsesAsciiMinus()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            // Swedish formats negative numbers with U+2212; the text form must stay culture-independent.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");

            Assert.Equal("-2/5", new BigRational(-2, 5).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
