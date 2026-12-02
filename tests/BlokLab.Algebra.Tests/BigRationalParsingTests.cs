using System.Globalization;
using System.Numerics;

namespace BlokLab.Algebra.Tests;

public class BigRationalParsingTests
{
    [Theory]
    [InlineData("3", 3, 1)]
    [InlineData("-2/5", -2, 5)]
    [InlineData("0.25", 1, 4)]
    [InlineData("0,5", 1, 2)]
    [InlineData("0,125", 1, 8)]
    [InlineData("−3/9", -1, 3)]
    [InlineData("-3/9", -1, 3)]
    [InlineData("+7", 7, 1)]
    [InlineData("4/8", 1, 2)]
    [InlineData("1.5/0.5", 3, 1)]
    [InlineData("0", 0, 1)]
    [InlineData("-0", 0, 1)]
    [InlineData("007", 7, 1)]
    [InlineData("2.50", 5, 2)]
    [InlineData("  3/4  ", 3, 4)]
    [InlineData("3 / 4", 3, 4)]
    [InlineData("12,0", 12, 1)]
    public void TryParse_ValidText_ReturnsExactValue(string text, long numerator, long denominator)
    {
        Assert.True(BigRational.TryParse(text, out BigRational value));
        Assert.Equal(new BigRational(numerator, denominator), value);
        Assert.Equal(value, BigRational.Parse(text));
    }

    [Fact]
    public void Parse_HugeNumber_IsExact()
    {
        string digits = "1" + new string('0', 400);

        BigRational value = BigRational.Parse(digits + "/3");

        Assert.Equal(BigInteger.Pow(10, 400), value.Numerator);
        Assert.Equal(new BigInteger(3), value.Denominator);
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("1/0,0")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-")]
    [InlineData("--3")]
    [InlineData("+-3")]
    [InlineData("3/")]
    [InlineData("/3")]
    [InlineData("3/-4")]
    [InlineData("1/2/3")]
    [InlineData("1.2.3")]
    [InlineData("1,")]
    [InlineData(",5")]
    [InlineData(".5")]
    [InlineData("5.")]
    [InlineData("1 000")]
    [InlineData("- 3")]
    [InlineData("1e3")]
    [InlineData("0x10")]
    [InlineData("٣")]
    [InlineData("３")]
    public void TryParse_InvalidText_ReturnsFalse(string text)
    {
        Assert.False(BigRational.TryParse(text, out BigRational value));
        Assert.Equal(BigRational.Zero, value);
    }

    [Fact]
    public void TryParse_Null_ReturnsFalse()
    {
        Assert.False(BigRational.TryParse(null, out _));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1/0")]
    public void Parse_InvalidText_ThrowsFormatException(string text)
    {
        Assert.Throws<FormatException>(() => BigRational.Parse(text));
    }

    [Fact]
    public void Parse_ToStringOutput_RoundTrips()
    {
        Property.ForAll(20261203, 500, r => new BigRational(r.NextInt64(-1_000_000, 1_000_001), r.NextInt64(1, 1_000_001)), v => (int)v.Numerator.GetBitLength(), v =>
        {
            Assert.Equal(v, BigRational.Parse(v.ToString()));
        });
    }

    [Fact]
    public void Parse_IndependentOfCurrentCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pl-PL");
            Assert.Equal(new BigRational(1, 4), BigRational.Parse("0.25"));
            Assert.Equal(new BigRational(1, 4), BigRational.Parse("0,25"));

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal(new BigRational(1, 4), BigRational.Parse("0,25"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(1, 3, 1.0 / 3.0)]
    [InlineData(-2, 3, -2.0 / 3.0)]
    [InlineData(1, 8, 0.125)]
    [InlineData(7, 1, 7.0)]
    [InlineData(0, 1, 0.0)]
    [InlineData(-5, 2, -2.5)]
    public void ToDouble_SmallValues_MatchesDoubleDivision(long numerator, long denominator, double expected)
    {
        Assert.Equal(expected, new BigRational(numerator, denominator).ToDouble());
    }

    [Fact]
    public void ToDouble_HugeNumeratorAndDenominator_IsScaledCorrectly()
    {
        BigInteger tenTo400 = BigInteger.Pow(10, 400);

        Assert.Equal(1.0, new BigRational(tenTo400 + 1, tenTo400).ToDouble());
        Assert.Equal(-0.5, new BigRational(-tenTo400, 2 * tenTo400 + 0).ToDouble());
        Assert.Equal(1.0 / 3.0, new BigRational(tenTo400 + 1, (3 * tenTo400) + 3).ToDouble());
    }

    [Fact]
    public void ToDouble_ExactTies_RoundToEven()
    {
        BigInteger twoTo53 = BigInteger.Pow(2, 53);

        // 2^53 + 1 lies halfway between 2^53 and 2^53 + 2: the even mantissa (2^53) wins.
        Assert.Equal(9007199254740992.0, new BigRational(twoTo53 + 1).ToDouble());
        // 2^53 + 3 lies halfway between 2^53 + 2 and 2^53 + 4: the even mantissa (2^53 + 4) wins.
        Assert.Equal(9007199254740996.0, new BigRational(twoTo53 + 3).ToDouble());
        // Just above the tie rounds up.
        Assert.Equal(9007199254740994.0, new BigRational((2 * twoTo53) + 3, 2).ToDouble());
    }

    [Fact]
    public void ToDouble_BeyondDoubleRange_GivesInfinityOrZero()
    {
        BigInteger tenTo400 = BigInteger.Pow(10, 400);

        Assert.Equal(double.PositiveInfinity, new BigRational(tenTo400).ToDouble());
        Assert.Equal(double.NegativeInfinity, new BigRational(-tenTo400).ToDouble());
        Assert.Equal(0.0, new BigRational(1, tenTo400).ToDouble());
    }

    [Fact]
    public void ToDouble_LargeButRepresentable_IsWithinOneUlp()
    {
        BigInteger numerator = BigInteger.Pow(3, 500);
        BigInteger denominator = BigInteger.Pow(2, 700);
        double expected = Math.Exp((500 * Math.Log(3)) - (700 * Math.Log(2)));

        double actual = new BigRational(numerator, denominator).ToDouble();

        Assert.True(Math.Abs(actual - expected) <= 1e-12 * expected, $"{actual} vs {expected}");
    }

    [Fact]
    public void ToDouble_RandomFractions_MatchesDecimalConversion()
    {
        Property.ForAll(20261204, 500, r => new BigRational(r.NextInt64(-1_000_000_000, 1_000_000_001), r.NextInt64(1, 1_000_000_001)), v => (int)v.Numerator.GetBitLength(), v =>
        {
            // Both are exact integers below 2^53, so plain double division is correctly rounded.
            double expected = (double)v.Numerator / (double)v.Denominator;
            Assert.Equal(expected, v.ToDouble());
        });
    }
}
