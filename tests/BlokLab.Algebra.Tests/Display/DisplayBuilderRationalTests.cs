using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class DisplayBuilderRationalTests
{
    private static RationalFunction F(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return result.Value.ToRationalFunction();
    }

    private static string Show(string text) => DisplayText.Render(DisplayBuilder.FromRational(F(text)));

    // 20 cases, including those from the plan (the input is normalized first, so its form does not matter).

    [Theory]
    [InlineData("G1/(1-G1H1)", "G1/(1 − G1H1)")]
    [InlineData("-H1/(1+G1G2H1)", "−H1/(1 + G1G2H1)")]
    [InlineData("2/(s^2+s+2)", "2/(s^2 + s + 2)")]
    [InlineData("(G1+G2)/(1+G1H1+G2H1)", "(G1 + G2)/(1 + G1H1 + G2H1)")]
    [InlineData("G1G2/(G1G2H1+1)", "G1G2/(1 + G1G2H1)")]
    [InlineData("(s+1)(s+2)/(s+1)", "s + 2")]
    [InlineData("-G1", "−G1")]
    [InlineData("0", "0")]
    [InlineData("-(G1+G2)/(1+G1H1)", "−(G1 + G2)/(1 + G1H1)")]
    [InlineData("(1-G1)/(1+H1)", "(1 − G1)/(1 + H1)")]
    [InlineData("1/(2s+2)", "1/(2s + 2)")]
    [InlineData("(s+1)/2", "(s + 1)/2")]
    [InlineData("K/(Ts+1)", "K/(Ts + 1)")]
    [InlineData("1/s", "1/s")]
    [InlineData("G1/(G1H1-1)", "−G1/(1 − G1H1)")]
    [InlineData("ω_n^2/(s^2+2ζω_n s+ω_n^2)", "ω_n^2/(s^2 + 2ζω_ns + ω_n^2)")]
    [InlineData("10/(s(s+1))", "10/(s^2 + s)")]
    [InlineData("(1-s)/(s+1)", "(−s + 1)/(s + 1)")]
    [InlineData("1/2", "1/2")]
    [InlineData("-3/4", "−3/4")]
    public void FromRational_Cases(string input, string expected)
    {
        Assert.Equal(expected, Show(input));
    }

    // Structure

    [Fact]
    public void Structure_MinusBeforeFraction()
    {
        MathNode node = DisplayBuilder.FromRational(F("-H1/(1+G1H1)"));

        Sum sum = Assert.IsType<Sum>(node);
        SumTerm term = Assert.Single(sum.Terms);
        Assert.True(term.Negative);
        Fraction fraction = Assert.IsType<Fraction>(term.Node);
        Assert.Equal(new MathNode.Symbol("H", "1"), fraction.Numerator);
        Assert.Equal(Plus(new Number(1)), Assert.IsType<Sum>(fraction.Denominator).Terms[0]);
    }

    [Fact]
    public void Structure_DenominatorOne_IsPolynomial()
    {
        RationalFunction f = F("G1 + 1");

        Assert.Equal(DisplayBuilder.FromPolynomial(f.Numerator), DisplayBuilder.FromRational(f));
    }

    [Fact]
    public void Structure_PlainFraction()
    {
        Assert.Equal(
            new Fraction(new MathNode.Symbol("G", "1"), SumOf(Plus(new Number(1)), Minus(ProductOf(new MathNode.Symbol("G", "1"), new MathNode.Symbol("H", "1"))))),
            DisplayBuilder.FromRational(F("G1/(1-G1H1)")));
    }
}
