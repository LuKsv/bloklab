using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;

namespace BlokLab.Algebra.Tests;

/// <summary>The examples of src/BlokLab.Algebra/README.md, with the results stated there.</summary>
public class ReadmeExamplesTests
{
    private static readonly RationalFunction G1 = RationalFunction.Of(new Symbol("G1"));
    private static readonly RationalFunction G2 = RationalFunction.Of(new Symbol("G2"));
    private static readonly RationalFunction H1 = RationalFunction.Of(new Symbol("H1"));
    private static readonly RationalFunction Gz = G1 * G2 / (1 + (G1 * G2 * H1));

    [Fact]
    public void Numbers()
    {
        BigRational half = BigRational.Parse("0,5");
        Assert.Equal(new BigRational(5, 6), half + new BigRational(1, 3));
    }

    [Fact]
    public void RationalFunctions_FeedbackIsEquivalentToOtherForm()
    {
        Assert.True(RationalFunction.IsEquivalent(Gz, 1 / ((1 / (G1 * G2)) + H1)));
    }

    [Fact]
    public void Substitution_AndEvaluation()
    {
        var s = RationalFunction.Of(Symbol.S);
        RationalFunction t = Gz.SubstituteAll(new Dictionary<Symbol, RationalFunction>
        {
            [new Symbol("G1")] = 1 / (s + 1),
            [new Symbol("G2")] = 2 / s,
            [new Symbol("H1")] = 1,
        });

        Assert.Equal("2/(s² + s + 2)", UnicodeFormatter.Format(DisplayBuilder.FromRational(t)));
        Assert.Equal(new BigRational(1, 2), t.Evaluate(new Dictionary<Symbol, BigRational> { [Symbol.S] = 1 }));
    }

    [Fact]
    public void TypedFormula_ShownAsTyped_AndValue()
    {
        ParseResult result = ExprParser.Parse("K/(T*s+1)");
        Assert.True(result.IsSuccess);
        Expr block = result.Value!;

        Assert.Equal("K/(Ts + 1)", UnicodeFormatter.Format(DisplayBuilder.FromExpr(block)));
        var k = RationalFunction.Of(new Symbol("K"));
        var t = RationalFunction.Of(new Symbol("T"));
        Assert.Equal(k / ((t * RationalFunction.Of(Symbol.S)) + 1), block.ToRationalFunction());
    }

    [Fact]
    public void TypedFormula_Error()
    {
        ParseResult bad = ExprParser.Parse("1/(s+2");

        Assert.False(bad.IsSuccess);
        Assert.Equal(6, bad.Errors[0].Position);
        Assert.Equal("Brakuje nawiasu zamykającego „)” do nawiasu „(” na pozycji 3.", bad.Errors[0].Message);
    }

    [Fact]
    public void Display_AllFormats()
    {
        MathNode node = DisplayBuilder.FromRational(Gz);

        Assert.Equal("G1*G2/(1 + G1*G2*H1)", TextFormatter.Format(node));
        Assert.Equal("G₁G₂/(1 + G₁G₂H₁)", UnicodeFormatter.Format(node));
        Assert.Equal(@"\frac{G_{1} G_{2}}{1 + G_{1} G_{2} H_{1}}", LatexFormatter.Format(node));
        string mathML = MathMLFormatter.Format(node, block: true);
        Assert.StartsWith("<math display=\"block\"", mathML, StringComparison.Ordinal);
        Assert.Contains("<mfrac>", mathML, StringComparison.Ordinal);
    }

    [Fact]
    public void PolynomialGcd()
    {
        var p = Polynomial.Of(Symbol.S);
        Assert.Equal(p + 1, Polynomial.Gcd((p + 1) * (p + 2), (p + 1) * (p + 3)));
    }
}
