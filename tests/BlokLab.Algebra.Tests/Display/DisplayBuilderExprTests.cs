using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class DisplayBuilderExprTests
{
    private static readonly MathNode S = new MathNode.Symbol("s");
    private static readonly MathNode K = new MathNode.Symbol("K");
    private static readonly MathNode T = new MathNode.Symbol("T");
    private static readonly MathNode G1 = new MathNode.Symbol("G", "1");
    private static readonly MathNode G2 = new MathNode.Symbol("G", "2");
    private static readonly MathNode H1 = new MathNode.Symbol("H", "1");

    private static MathNode N(long value) => new Number(value);

    private static MathNode Show(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return DisplayBuilder.FromExpr(result.Value);
    }

    // Examples from the plan: no parentheses around a whole numerator or denominator.

    [Fact]
    public void FirstOrderLag_InS()
    {
        Assert.Equal(new Fraction(N(1), SumOf(Plus(S), Plus(N(2)))), Show("1/(s+2)"));
    }

    [Fact]
    public void FirstOrderLag_WithTimeConstant()
    {
        Assert.Equal(new Fraction(K, SumOf(Plus(ProductOf(T, S)), Plus(N(1)))), Show("K/(Ts+1)"));
    }

    [Fact]
    public void Integrator_WithLag_KeepsProduct()
    {
        // Not expanded to s^2 + s: shown as typed.
        Assert.Equal(new Fraction(N(10), ProductOf(S, new Group(SumOf(Plus(S), Plus(N(1)))))), Show("10/(s(s+1))"));
    }

    // More expressions (15 in total with the three above)

    [Fact]
    public void ParenthesizedNumerator_LosesParentheses()
    {
        Assert.Equal(new Fraction(SumOf(Plus(S), Plus(N(1))), SumOf(Plus(S), Plus(N(2)))), Show("(s+1)/(s+2)"));
    }

    [Fact]
    public void ProductOfBinomials_KeepsGroups()
    {
        Assert.Equal(ProductOf(new Group(SumOf(Plus(S), Plus(N(1)))), new Group(SumOf(Plus(S), Plus(N(2))))), Show("(s+1)(s+2)"));
    }

    [Fact]
    public void ImplicitProductUnderFraction()
    {
        // 1/2s = 1/(2s)
        Assert.Equal(new Fraction(N(1), ProductOf(N(2), S)), Show("1/2s"));
    }

    [Fact]
    public void Powers_AndNegativeExponent()
    {
        Assert.Equal(new Power(S, N(2)), Show("s^2"));
        Assert.Equal(new Power(S, Negate(N(1))), Show("s^-1"));
        Assert.Equal(new Power(new Group(SumOf(Plus(S), Plus(N(1)))), N(2)), Show("(s+1)^2"));
    }

    [Fact]
    public void UnaryMinus_BeforePower()
    {
        Assert.Equal(Negate(new Power(S, N(2))), Show("-s^2"));
        Assert.Equal(new Power(new Group(Negate(N(2))), N(2)), Show("(-2)^2"));
    }

    [Fact]
    public void SecondOrderSystem_WithGreekSubscripts()
    {
        MathNode wn = new MathNode.Symbol("ω", "n");
        MathNode zeta = new MathNode.Symbol("ζ");
        MathNode wn2 = new Power(wn, N(2));

        Assert.Equal(
            new Fraction(wn2, SumOf(Plus(new Power(S, N(2))), Plus(ProductOf(N(2), zeta, wn, S)), Plus(wn2))),
            Show("ω_n^2/(s^2+2ζω_n s+ω_n^2)"));
    }

    [Fact]
    public void ClosedLoop_WithProductsAndMinus()
    {
        Assert.Equal(new Fraction(G1, SumOf(Plus(N(1)), Minus(ProductOf(G1, H1)))), Show("G1/(1 - G1H1)"));
        Assert.Equal(new Fraction(ProductOf(G1, G2), SumOf(Plus(N(1)), Plus(ProductOf(G1, G2, H1)))), Show("G1*G2/(1+G1·G2·H1)"));
    }

    [Fact]
    public void PiController_SubscriptAndNestedFraction()
    {
        MathNode kp = new MathNode.Symbol("K", "p");

        Assert.Equal(ProductOf(kp, new Group(SumOf(Plus(N(1)), Plus(new Fraction(N(1), ProductOf(T, S)))))), Show("K_p(1 + 1/(Ts))"));
    }

    [Fact]
    public void DecimalNumbers_KeepDecimalStyle()
    {
        Assert.Equal(new Fraction(new Number(new BigRational(1, 2), NumberStyle.Decimal), SumOf(Plus(S), Plus(N(1)))), Show("0,5/(s+1)"));
        Assert.Equal(ProductOf(new Number(new BigRational(5, 2), NumberStyle.Decimal), S), Show("2.5s"));
    }

    [Fact]
    public void SignedOperands_GetParentheses()
    {
        Assert.Equal(SumOf(Plus(S), Minus(new Group(SumOf(Plus(N(1)), Plus(K))))), Show("s - (1 + K)"));
        Assert.Equal(SumOf(Plus(S), Plus(new Group(Negate(K)))), Show("s + -K"));
        Assert.Equal(ProductOf(N(2), new Group(Negate(S))), Show("2*-s"));
        Assert.Equal(Negate(new Group(SumOf(Plus(G1), Plus(G2)))), Show("-(G1+G2)"));
        Assert.Equal(SumOf(Minus(S), Plus(N(1))), Show("-s + 1"));
    }

    [Fact]
    public void Chains_AreFlat()
    {
        Assert.Equal(SumOf(Plus(N(1)), Plus(S), Minus(K), Plus(T)), Show("1 + s - K + T"));
        Assert.Equal(ProductOf(G1, G2, H1, S), Show("G1 G2·H1*s"));
    }

    [Fact]
    public void NestedFractions_StayNested()
    {
        Assert.Equal(new Fraction(new Fraction(N(1), S), SumOf(Plus(N(1)), Plus(new Fraction(N(1), S)))), Show("(1/s)/(1 + 1/s)"));
    }

    // Nothing is simplified.

    [Theory]
    [InlineData("s/s")]
    [InlineData("(s+1)(s-1)/(s-1)")]
    [InlineData("2*3")]
    [InlineData("s - s")]
    public void NoSimplification(string text)
    {
        MathNode node = Show(text);

        Assert.NotEqual(DisplayBuilder.FromRational(ExprParser.Parse(text).Value!.ToRationalFunction()), node);
    }
}
