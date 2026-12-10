using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

public class NumberFormatTests
{
    private static MathNode Rational(long numerator, long denominator) => new MathNode.Number(new BigRational(numerator, denominator));

    private static string[] AllFormats(MathNode node) =>
    [
        TextFormatter.Format(node),
        UnicodeFormatter.Format(node),
        LatexFormatter.Format(node),
        MathMLFormatter.Format(node),
    ];

    [Fact]
    public void Decimal_HalfIsZeroCommaFive_InEveryFormatter()
    {
        MathNode node = NumberFormat.Decimals().Apply(Rational(1, 2));

        string[] all = AllFormats(node);
        Assert.Equal(["0,5", "0,5", "0{,}5"], all[..3]);
        Assert.Contains("<mn>0,5</mn>", all[3], StringComparison.Ordinal);
    }

    [Fact]
    public void Decimal_ThirdIsRoundedToThreeDigits()
    {
        MathNode node = NumberFormat.Decimals(3).Apply(Rational(1, 3));

        Assert.Equal("0,333", UnicodeFormatter.Format(node));
        Assert.Equal("0,333", TextFormatter.Format(node));
    }

    [Theory]
    [InlineData(2, 3, 3, "0,667")]
    [InlineData(1, 8, 2, "0,13")]
    [InlineData(1, 3, 0, "0")]
    [InlineData(2, 3, 0, "1")]
    [InlineData(999, 1000, 2, "1")]
    [InlineData(5, 4, 3, "1,25")]
    [InlineData(1, 1000, 2, "0")]
    public void Decimal_RoundsHalfUp_AndDropsTrailingZeros(long numerator, long denominator, int digits, string expected)
    {
        MathNode node = NumberFormat.Decimals(digits).Apply(Rational(numerator, denominator));

        Assert.Equal(expected, UnicodeFormatter.Format(node));
    }

    [Fact]
    public void Dot_IsUsedInEveryFormatter_WhenAsked()
    {
        MathNode node = NumberFormat.Decimals(3, '.').Apply(Rational(1, 3));

        string[] all = AllFormats(node);
        Assert.Equal(["0.333", "0.333", "0.333"], all[..3]);
        Assert.Contains("<mn>0.333</mn>", all[3], StringComparison.Ordinal);
    }

    [Fact]
    public void Fractions_TurnADecimalNumberBackIntoAFraction()
    {
        MathNode decimalNode = new MathNode.Number(new BigRational(1, 2), NumberStyle.Decimal);

        Assert.Equal("1/2", TextFormatter.Format(NumberFormat.Fractions.Apply(decimalNode)));
    }

    [Fact]
    public void Apply_ReachesNumbersInsideSumsProductsFractionsAndMatrices()
    {
        MathNode half = Rational(1, 2);
        MathNode third = Rational(1, 3);
        MathNode node = MathNode.SumOf(
            MathNode.Plus(MathNode.ProductOf(half, new MathNode.Symbol("s"))),
            MathNode.Minus(new MathNode.Fraction(third, new MathNode.Group(MathNode.SumOf(MathNode.Plus(new MathNode.Symbol("s")), MathNode.Plus(half))))));

        string text = TextFormatter.Format(NumberFormat.Decimals().Apply(node));

        Assert.Contains("0,5", text, StringComparison.Ordinal);
        Assert.Contains("0,333", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/2", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Integers_AreUntouched_AndDigitsAreChecked()
    {
        MathNode three = new MathNode.Number(new BigRational(3));

        Assert.Equal(three, NumberFormat.Decimals().Apply(three));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumberFormat.Decimals(31).Apply(three));
    }
}
