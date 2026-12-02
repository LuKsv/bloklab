using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class LatexFormatterTests
{
    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);
    private static readonly Polynomial PG1 = Polynomial.Of(new Symbol("G1"));
    private static readonly Polynomial PG2 = Polynomial.Of(new Symbol("G2"));
    private static readonly Polynomial PH1 = Polynomial.Of(new Symbol("H1"));

    private static string Rational(Polynomial numerator, Polynomial denominator) =>
        LatexFormatter.Format(DisplayBuilder.FromRational(new RationalFunction(numerator, denominator)));

    private static string Poly(Polynomial polynomial) => LatexFormatter.Format(DisplayBuilder.FromPolynomial(polynomial));

    private static string Typed(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return LatexFormatter.Format(DisplayBuilder.FromExpr(result.Value!));
    }

    // Examples from the plan

    [Fact]
    public void Format_FeedbackLoop_FracWithSubscripts()
    {
        Assert.Equal(@"\frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}", Rational(PG1 * PG2, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_GreekSymbol_Command()
    {
        Assert.Equal(@"\omega_{n}", LatexFormatter.Format(FromSymbol(new Symbol("ω_n"))));
    }

    [Fact]
    public void Format_ProductOfNumbers_Cdot()
    {
        Assert.Equal(@"2 \cdot 3", LatexFormatter.Format(ProductOf(new Number(2), new Number(3))));
    }

    [Fact]
    public void Format_NumberBeforeSymbol_NoCdot()
    {
        Assert.Equal(@"s^{2} + 2 s + 4", Poly(PS.Pow(2) + (2 * PS) + 4));
    }

    // Results (docs/MATH.md §7)

    [Fact]
    public void Format_NegativeNumerator_MinusBeforeFrac()
    {
        Assert.Equal(@"-\frac{H_{1}}{1 + G_{1} G_{2} H_{1}}", Rational(-PH1, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_SumCoefficientOfS_InParentheses()
    {
        Polynomial t1 = Polynomial.Of(new Symbol("T1"));
        Polynomial t2 = Polynomial.Of(new Symbol("T2"));
        Assert.Equal(@"(T_{1} + T_{2}) s + 1", Poly(((t1 + t2) * PS) + 1));
    }

    [Fact]
    public void Format_FractionCoefficient_AsFrac()
    {
        Assert.Equal(@"-\frac{3}{4} + \frac{1}{2} G_{1}", Poly((new BigRational(1, 2) * PG1) - new BigRational(3, 4)));
    }

    // Symbols

    [Theory]
    [InlineData("K_p", @"K_{p}")]
    [InlineData("G10", @"G_{10}")]
    [InlineData("G_z1", @"G_{z1}")]
    [InlineData("H2_a", @"H_{2,a}")]
    [InlineData("Ω", @"\Omega")]
    [InlineData("Τ", "T")]
    [InlineData("K_ζn", @"K_{\zeta n}")]
    public void Format_Symbol(string name, string expected)
    {
        Assert.Equal(expected, LatexFormatter.Format(FromSymbol(new Symbol(name))));
    }

    // Numbers, powers, parentheses

    [Fact]
    public void Format_DecimalNumber_BracedComma()
    {
        Assert.Equal("0{,}5 s", Typed("0,5s"));
    }

    [Fact]
    public void Format_NumberAfterSymbol_Cdot()
    {
        Assert.Equal(@"s \cdot 0{,}25", Typed("s*0.25"));
    }

    [Fact]
    public void Format_NegativeExponent_InBraces()
    {
        Assert.Equal("s^{-1}", LatexFormatter.Format(new Power(new MathNode.Symbol("s"), FromNumber(-1))));
    }

    [Fact]
    public void Format_FractionAsBase_LeftRightParentheses()
    {
        Assert.Equal(@"\left(\frac{1}{s}\right)^{2}", Typed("(1/s)^2"));
    }

    [Fact]
    public void Format_UngroupedBases_GetParentheses()
    {
        Assert.Equal(@"\left(\frac{1}{2}\right)^{3}", LatexFormatter.Format(new Power(new Number(new BigRational(1, 2)), new Number(3))));
        Assert.Equal("(s + 1)^{2}", LatexFormatter.Format(new Power(SumOf(Plus(new MathNode.Symbol("s")), Plus(new Number(1))), new Number(2))));
    }

    [Fact]
    public void Format_SumAsBase_PlainParentheses()
    {
        Assert.Equal(@"-K_{p} (s + 1)^{2}", Typed("-K_p(s+1)^2"));
    }

    [Fact]
    public void Format_SecondOrder_GreekLettersAndPowers()
    {
        Assert.Equal(@"\frac{\omega_{n}^{2}}{s^{2} + 2 \zeta \omega_{n} s + \omega_{n}^{2}}", Typed("ω_n^2/(s^2 + 2ζω_n s + ω_n^2)"));
    }

    [Fact]
    public void Format_NestedFractions_NoParentheses()
    {
        Assert.Equal(@"\frac{10}{s (s + 1)}", Typed("10/(s(s+1))"));
    }

    [Fact]
    public void Format_SubtractedSum_InParentheses()
    {
        Assert.Equal("a - (b - c)", Typed("a - (b - c)"));
    }

    [Fact]
    public void Format_Equation_WithText()
    {
        MathNode node = EquationOf(RowOf(new Text("T_z & 50%"), new MathNode.Symbol("Y")), ProductOf(new MathNode.Symbol("G", "1"), new MathNode.Symbol("U")));
        Assert.Equal(@"\text{T\_z \& 50\%} Y = G_{1} U", LatexFormatter.Format(node));
    }
}
