using System.Xml.Linq;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class MathMLFormatterTests
{
    private static readonly XNamespace Mml = "http://www.w3.org/1998/Math/MathML";

    private static readonly HashSet<string> CoreElements =
        ["math", "mrow", "mi", "mn", "mo", "mtext", "mfrac", "msub", "msup", "msubsup"];

    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);
    private static readonly Polynomial PG1 = Polynomial.Of(new Symbol("G1"));
    private static readonly Polynomial PG2 = Polynomial.Of(new Symbol("G2"));
    private static readonly Polynomial PH1 = Polynomial.Of(new Symbol("H1"));

    // Parses the markup as XML, checks the root and that only MathML Core elements are used, and returns the shape of
    // the formula below <math>, e.g. mfrac(mi:a mn:2): element names, token texts after a colon, children in parentheses.
    private static string Shape(MathNode node, bool block = false)
    {
        XDocument document = XDocument.Parse(MathMLFormatter.Format(node, block));
        XElement math = document.Root!;
        Assert.Equal(Mml + "math", math.Name);
        Assert.Equal(block ? "block" : null, (string?)math.Attribute("display"));
        Assert.All(math.DescendantsAndSelf(), e =>
        {
            Assert.Equal(Mml, e.Name.Namespace);
            Assert.Contains(e.Name.LocalName, CoreElements);
        });
        XElement only = Assert.Single(math.Elements());
        return ShapeOf(only);
    }

    private static string ShapeOf(XElement element) => element.HasElements
        ? $"{element.Name.LocalName}({string.Join(" ", element.Elements().Select(ShapeOf))})"
        : $"{element.Name.LocalName}:{element.Value}";

    private static MathNode Rational(Polynomial numerator, Polynomial denominator) =>
        DisplayBuilder.FromRational(new RationalFunction(numerator, denominator));

    private static MathNode Typed(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return DisplayBuilder.FromExpr(result.Value!);
    }

    [Fact]
    public void Format_FeedbackLoop_FractionOfProductsWithSubscripts()
    {
        Assert.Equal(
            "mfrac(mrow(msub(mi:G mn:1) mo:⁢ msub(mi:G mn:2)) mrow(mn:1 mo:+ mrow(msub(mi:G mn:1) mo:⁢ msub(mi:G mn:2) mo:⁢ msub(mi:H mn:1))))",
            Shape(Rational(PG1 * PG2, 1 + (PG1 * PG2 * PH1)), block: true));
    }

    [Fact]
    public void Format_NegativeResult_MinusBeforeFraction()
    {
        Assert.Equal("mrow(mo:− mfrac(msub(mi:H mn:1) mrow(mn:1 mo:+ msub(mi:G mn:1))))", Shape(Rational(-PH1, 1 + PG1)));
    }

    [Fact]
    public void Format_PolynomialInS_PowersAsMsup()
    {
        Assert.Equal("mrow(msup(mi:s mn:2) mo:+ mrow(mn:2 mo:⁢ mi:s) mo:+ mn:4)", Shape(DisplayBuilder.FromPolynomial(PS.Pow(2) + (2 * PS) + 4)));
    }

    [Fact]
    public void Format_SubscriptWithPower_Msubsup()
    {
        Assert.Equal("msubsup(mi:ω mi:n mn:2)", Shape(Typed("ω_n^2")));
    }

    [Theory]
    [InlineData("K_p", "msub(mi:K mi:p)")]
    [InlineData("G10", "msub(mi:G mn:10)")]
    [InlineData("G_z1", "msub(mi:G mrow(mi:z mn:1))")]
    [InlineData("H2_a", "msub(mi:H mrow(mn:2 mo:, mi:a))")]
    [InlineData("s", "mi:s")]
    public void Format_Symbol_Subscripts(string name, string expected)
    {
        Assert.Equal(expected, Shape(FromSymbol(new Symbol(name))));
    }

    [Fact]
    public void Format_SumCoefficient_Parenthesized()
    {
        Polynomial t1 = Polynomial.Of(new Symbol("T1"));
        Assert.Equal(
            "mrow(mrow(mrow(mo:( mrow(mn:1 mo:+ msub(mi:T mn:1)) mo:)) mo:⁢ mi:s) mo:+ mn:1)",
            Shape(DisplayBuilder.FromPolynomial(((t1 + 1) * PS) + 1)));
    }

    [Fact]
    public void Format_UngroupedSumAndNegationInProduct_Parenthesized()
    {
        MathNode a = new MathNode.Symbol("a");
        MathNode b = new MathNode.Symbol("b");
        MathNode node = ProductOf(Negate(a), SumOf(Plus(a), Minus(b)));
        Assert.Equal(
            "mrow(mrow(mo:( mrow(mo:− mi:a) mo:)) mo:⁢ mrow(mo:( mrow(mi:a mo:− mi:b) mo:)))",
            Shape(node));
    }

    [Fact]
    public void Format_NumbersInProduct_DotBeforeNumber()
    {
        Assert.Equal("mrow(mi:s mo:· mn:0,5)", Shape(Typed("s*0,5")));
    }

    [Fact]
    public void Format_FractionNumber_AsMfracAndParenthesizedBase()
    {
        Assert.Equal("msup(mrow(mo:( mfrac(mn:1 mn:2) mo:)) mn:3)", Shape(new Power(new Number(new BigRational(1, 2)), new Number(3))));
    }

    [Fact]
    public void Format_NegativeExponent_SignedRow()
    {
        Assert.Equal("msup(mi:s mrow(mo:− mn:1))", Shape(new Power(new MathNode.Symbol("s"), FromNumber(-1))));
    }

    [Fact]
    public void Format_TypedSecondOrder_Structure()
    {
        Assert.Equal(
            "mfrac(mn:10 mrow(mi:s mo:⁢ mrow(mo:( mrow(mi:s mo:+ mn:1) mo:))))",
            Shape(Typed("10/(s(s+1))")));
    }

    [Fact]
    public void Format_EquationWithText_EscapesSpecialCharacters()
    {
        MathNode node = EquationOf(RowOf(new Text("a < b & c"), new MathNode.Symbol("Y")), new MathNode.Symbol("U"));
        string markup = MathMLFormatter.Format(node);
        Assert.Contains("a &lt; b &amp; c", markup, StringComparison.Ordinal);
        Assert.Equal("mrow(mrow(mtext:a < b & c mi:Y) mo:= mi:U)", Shape(node));
    }

    [Fact]
    public void Format_AFunctionNameWithAnIndex_HasTheIndexBelow()
    {
        string markup = MathMLFormatter.Format(new MathNode.Function("U_R1", new MathNode.Symbol("s")));

        Assert.Contains("<msub><mi>U</mi><mi>R1</mi></msub>", markup, StringComparison.Ordinal);
        Assert.Contains("<mi>G</mi>", MathMLFormatter.Format(new MathNode.Function("G", new MathNode.Symbol("s"))), StringComparison.Ordinal);
    }

    [Fact]
    public void Format_InlineAndBlock_DisplayAttribute()
    {
        Assert.Equal("<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>K</mi></math>", MathMLFormatter.Format(new MathNode.Symbol("K")));
        Assert.Equal("<math display=\"block\" xmlns=\"http://www.w3.org/1998/Math/MathML\"><mi>K</mi></math>", MathMLFormatter.Format(new MathNode.Symbol("K"), block: true));
    }
}
