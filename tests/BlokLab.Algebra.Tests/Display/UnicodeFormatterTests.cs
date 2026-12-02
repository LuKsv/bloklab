using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class UnicodeFormatterTests
{
    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);
    private static readonly Polynomial PG1 = Polynomial.Of(new Symbol("G1"));
    private static readonly Polynomial PG2 = Polynomial.Of(new Symbol("G2"));
    private static readonly Polynomial PH1 = Polynomial.Of(new Symbol("H1"));

    private static string Rational(Polynomial numerator, Polynomial denominator) =>
        UnicodeFormatter.Format(DisplayBuilder.FromRational(new RationalFunction(numerator, denominator)));

    private static string Poly(Polynomial polynomial) => UnicodeFormatter.Format(DisplayBuilder.FromPolynomial(polynomial));

    private static string Typed(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return UnicodeFormatter.Format(DisplayBuilder.FromExpr(result.Value!));
    }

    // Examples from the plan

    [Fact]
    public void Format_FeedbackLoop_SubscriptsAndNoProductSigns()
    {
        Assert.Equal("G₁G₂/(1 + G₁G₂H₁)", Rational(PG1 * PG2, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_PolynomialInS_Superscripts()
    {
        Assert.Equal("s² + 2s + 4", Poly(PS.Pow(2) + (2 * PS) + 4));
    }

    [Fact]
    public void Format_NegativeNumerator_UnicodeMinusBeforeFraction()
    {
        Assert.Equal("−H₁/(1 + G₁G₂H₁)", Rational(-PH1, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_PositiveFeedback_UnicodeMinusInDenominator()
    {
        Assert.Equal("G₁/(1 − G₁H₁)", Rational(PG1, 1 - (PG1 * PH1)));
    }

    [Fact]
    public void Format_CubicInS_AllPowers()
    {
        Assert.Equal("s³ + 3s² + 2s + 5", Poly(PS.Pow(3) + (3 * PS.Pow(2)) + (2 * PS) + 5));
    }

    [Fact]
    public void Format_ProductDenominator_InParentheses()
    {
        Assert.Equal("1/(2H₁)", Rational(Polynomial.One, 2 * PH1));
    }

    [Fact]
    public void Format_SumCoefficientOfS_InParentheses()
    {
        Polynomial t1 = Polynomial.Of(new Symbol("T1"));
        Polynomial t2 = Polynomial.Of(new Symbol("T2"));
        Assert.Equal("(T₁ + T₂)s + 1", Poly(((t1 + t2) * PS) + 1));
    }

    // Subscripts

    [Theory]
    [InlineData("K_p", "Kₚ")]
    [InlineData("ω_n", "ωₙ")]
    [InlineData("G10", "G₁₀")]
    [InlineData("H2_a", "H₂,ₐ")]
    [InlineData("G_z1", "G_z1")]
    [InlineData("K_I", "K_I")]
    public void Format_Symbol_SubscriptCharactersOrFallback(string name, string expected)
    {
        Assert.Equal(expected, UnicodeFormatter.Format(FromSymbol(new Symbol(name))));
    }

    [Fact]
    public void Format_FallbackSubscriptInProduct_SeparatedByDot()
    {
        Assert.Equal("G_z1·H₁", UnicodeFormatter.Format(ProductOf(FromSymbol(new Symbol("G_z1")), FromSymbol(new Symbol("H1")))));
    }

    [Fact]
    public void Format_FallbackSubscriptWithPower_BaseInParentheses()
    {
        Assert.Equal("(G_z1)²", UnicodeFormatter.Format(new Power(FromSymbol(new Symbol("G_z1")), new Number(2))));
    }

    // Numbers and exponents

    [Fact]
    public void Format_NumberAfterFactor_DotBeforeIt()
    {
        Assert.Equal("s·2", UnicodeFormatter.Format(ProductOf(new MathNode.Symbol("s"), new Number(2))));
    }

    [Fact]
    public void Format_FractionCoefficient_InParentheses()
    {
        Assert.Equal("−3/4 + (1/2)G₁", Poly((new BigRational(1, 2) * PG1) - new BigRational(3, 4)));
    }

    [Fact]
    public void Format_NegativeExponent_SuperscriptMinus()
    {
        Assert.Equal("s⁻¹", UnicodeFormatter.Format(new Power(new MathNode.Symbol("s"), FromNumber(-1))));
    }

    [Fact]
    public void Format_NonIntegerExponent_FallsBackToCaret()
    {
        Assert.Equal("s^(1/2)", UnicodeFormatter.Format(new Power(new MathNode.Symbol("s"), new Number(new BigRational(1, 2)))));
    }

    // Typed formulas

    [Theory]
    [InlineData("K/(T*s+1)", "K/(Ts + 1)")]
    [InlineData("10/(s(s+1))", "10/(s(s + 1))")]
    [InlineData("0,5s", "0,5s")]
    [InlineData("-K_p(s+1)^2", "−Kₚ(s + 1)²")]
    [InlineData("ω_n^2/(s^2 + 2ζω_n s + ω_n^2)", "ωₙ²/(s² + 2ζωₙs + ωₙ²)")]
    [InlineData("s^12", "s¹²")]
    public void Format_TypedFormula(string typed, string expected)
    {
        Assert.Equal(expected, Typed(typed));
    }

    [Fact]
    public void Format_Equation_SidesWithEqualsSigns()
    {
        Assert.Equal("Y = G₁U", UnicodeFormatter.Format(EquationOf(new MathNode.Symbol("Y"), ProductOf(new MathNode.Symbol("G", "1"), new MathNode.Symbol("U")))));
    }
}
