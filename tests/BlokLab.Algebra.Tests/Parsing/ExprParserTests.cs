using BlokLab.Algebra.Parsing;

namespace BlokLab.Algebra.Tests.Parsing;

public class ExprParserTests
{
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);
    private static readonly RationalFunction K = RationalFunction.Of(new Symbol("K"));
    private static readonly RationalFunction T = RationalFunction.Of(new Symbol("T"));
    private static readonly RationalFunction T1 = RationalFunction.Of(new Symbol("T1"));
    private static readonly RationalFunction T2 = RationalFunction.Of(new Symbol("T2"));
    private static readonly RationalFunction G1 = RationalFunction.Of(new Symbol("G1"));
    private static readonly RationalFunction G2 = RationalFunction.Of(new Symbol("G2"));
    private static readonly RationalFunction H1 = RationalFunction.Of(new Symbol("H1"));
    private static readonly RationalFunction Kp = RationalFunction.Of(new Symbol("K_p"));
    private static readonly RationalFunction Wn = RationalFunction.Of(new Symbol("ω_n"));
    private static readonly RationalFunction Zeta = RationalFunction.Of(new Symbol("ζ"));

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    private static Expr ParseOk(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, result.Errors.Count > 0 ? $"{result.Errors[0].Position}: {result.Errors[0].Message}" : "");
        Assert.Empty(result.Errors);
        return result.Value;
    }

    private static RationalFunction Value(string text) => ParseOk(text).ToRationalFunction();

    // Values (each compared with the function built by hand)

    public static TheoryData<string, RationalFunction> ValueCases => new()
    {
        { "1/2s", 1 / (2 * S) },
        { "K/(T*s+1)", K / ((T * S) + 1) },
        { "K/(Ts+1)", K / ((T * S) + 1) },
        { "-s^2", -S.Pow(2) },
        { "(s+1)(s+2)", (S + 1) * (S + 2) },
        { "s^-1", 1 / S },
        { "s^(-2)", 1 / S.Pow(2) },
        { "ω_n^2/(s^2+2ζω_n s+ω_n^2)", Wn.Pow(2) / (S.Pow(2) + (2 * Zeta * Wn * S) + Wn.Pow(2)) },
        { "ω_n²/(s² + 2ζω_n s + ω_n²)", Wn.Pow(2) / (S.Pow(2) + (2 * Zeta * Wn * S) + Wn.Pow(2)) },
        { "G1/(1+G1H1)", G1 / (1 + (G1 * H1)) },
        { "G1G2/(1 − G1·G2·H1)", G1 * G2 / (1 - (G1 * G2 * H1)) },
        { "2", RationalFunction.Constant(2) },
        { "0,5s", R(1, 2) * S },
        { "1.5/s", R(3, 2) / S },
        { "-(-s)", S },
        { "--s", S },
        { "+s", S },
        { "2-3-4", RationalFunction.Constant(-5) },
        { "12/3/2", RationalFunction.Constant(2) },
        { "2*3^2", RationalFunction.Constant(18) },
        { "(2*3)^2", RationalFunction.Constant(36) },
        { "-2^2", RationalFunction.Constant(-4) },
        { "(-2)^2", RationalFunction.Constant(4) },
        { "2s^2", 2 * S.Pow(2) },
        { "(2s)^2", 4 * S.Pow(2) },
        { "K_p(1 + 1/(T s))", Kp * (1 + (1 / (T * S))) },
        { "1/(s(s+1)(s+2))", 1 / (S * (S + 1) * (S + 2)) },
        { "K/((T1 s+1)(T2 s+1))", K / (((T1 * S) + 1) * ((T2 * S) + 1)) },
        { "s / s", RationalFunction.One },
        { "1/2*s", R(1, 2) * S },
        { "1 / 2 s", 1 / (2 * S) },
        { "s^0", RationalFunction.One },
        { "s^+3", S.Pow(3) },
        { "3(s+1)", 3 * (S + 1) },
        { "s × 2", 2 * S },
    };

    [Theory]
    [MemberData(nameof(ValueCases))]
    public void Parse_Value(string text, RationalFunction expected)
    {
        Assert.Equal(expected, Value(text));
    }

    // Tree shapes

    [Fact]
    public void ImplicitProduct_BindsTighterThanDivision()
    {
        Expr expr = ParseOk("1/2s");

        Expr.Div div = Assert.IsType<Expr.Div>(expr);
        Expr.Mul mul = Assert.IsType<Expr.Mul>(div.Right);
        Assert.True(mul.Implicit);
    }

    [Fact]
    public void UnaryMinus_AppliesToPower()
    {
        Expr.Neg neg = Assert.IsType<Expr.Neg>(ParseOk("-s^2"));

        Assert.Equal(2, Assert.IsType<Expr.Pow>(neg.Operand).Exponent);
    }

    [Fact]
    public void ExplicitAndImplicitProducts_AreMarked()
    {
        Assert.False(Assert.IsType<Expr.Mul>(ParseOk("G1*G2")).Implicit);
        Assert.True(Assert.IsType<Expr.Mul>(ParseOk("G1G2")).Implicit);
        Assert.False(Assert.IsType<Expr.Mul>(ParseOk("G1·G2")).Implicit);
    }

    [Fact]
    public void Operators_AreLeftAssociative()
    {
        Expr.Sub outer = Assert.IsType<Expr.Sub>(ParseOk("a-b-c"));

        Assert.IsType<Expr.Sub>(outer.Left);
        Assert.IsType<Expr.Symbol>(outer.Right);
    }

    [Fact]
    public void Positions_PointIntoTheText()
    {
        Expr.Div div = Assert.IsType<Expr.Div>(ParseOk("K/(T*s + 1)"));

        Assert.Equal(0, div.Position);
        Assert.Equal(0, div.Left.Position);
        Assert.Equal(2, div.Right.Position); // the parenthesis
        Expr.Add add = Assert.IsType<Expr.Add>(div.Right);
        Assert.Equal(3, add.Left.Position);
        Assert.Equal(9, add.Right.Position);
        Expr.Mul product = Assert.IsType<Expr.Mul>(ParseOk("2 * -s"));
        Assert.Equal(4, Assert.IsType<Expr.Neg>(product.Right).Position);
    }

    // Errors

    [Theory]
    [InlineData("1/(s+", 5, "urywa się")]
    [InlineData("(s+1", 4, "Brakuje nawiasu zamykającego")]
    [InlineData("s^1.5", 2, "liczbą całkowitą")]
    [InlineData("s^1,5", 2, "liczbą całkowitą")]
    [InlineData("2++", 3, "urywa się")]
    [InlineData(")", 0, "nie ma pasującego „(”")]
    [InlineData("s+1)", 3, "nie ma pasującego „(”")]
    [InlineData("", 0, "pusty")]
    [InlineData("   ", 0, "pusty")]
    [InlineData("*s", 0, "Przed „*” brakuje")]
    [InlineData("s*", 2, "urywa się")]
    [InlineData("()", 1, "Nawias jest pusty")]
    [InlineData("s^", 2, "brakuje wykładnika")]
    [InlineData("s^K", 2, "liczbą całkowitą")]
    [InlineData("s^2^3", 3, "Potęgę potęgi")]
    [InlineData("s 2", 2, "brakuje znaku działania")]
    [InlineData("(s 2)", 3, "brakuje znaku działania")]
    [InlineData("s^(2", 4, "Brakuje nawiasu zamykającego")]
    [InlineData("s^2000", 2, "za duży")]
    [InlineData("1 & 2", 2, "Nieoczekiwany znak „&”")]
    [InlineData("Gp_", 2, "Po znaku „_”")]
    public void Parse_Invalid_ReportsPositionAndMessage(string text, int position, string messagePart)
    {
        ParseResult result = ExprParser.Parse(text);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        ParseError error = Assert.Single(result.Errors);
        Assert.Equal(position, error.Position);
        Assert.Contains(messagePart, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ExprParser.Parse(null!));
    }

    // Property: printing a random tree with full parentheses and parsing it back gives the same function.

    [Fact]
    public void Parse_OfPrintedTree_GivesSameFunction()
    {
        Property.ForAll(20261242, 300, r => RandomExpr(r, 4), e => Print(e).Length, expr =>
        {
            RationalFunction expected;
            try
            {
                expected = expr.ToRationalFunction();
            }
            catch (DivideByZeroException)
            {
                return;
            }

            Assert.Equal(expected, Value(Print(expr)));
        });
    }

    private static readonly string[] Names = ["G1", "H1", "s", "K_p"];

    private static Expr RandomExpr(Random random, int depth)
    {
        if (depth == 0 || random.Next(4) == 0)
        {
            return random.Next(2) == 0
                ? new Expr.Number(new BigRational(random.Next(0, 10), random.Next(1, 3)))
                : new Expr.Symbol(new Symbol(Names[random.Next(Names.Length)]));
        }

        Expr left = RandomExpr(random, depth - 1);
        return random.Next(7) switch
        {
            0 => new Expr.Add(left, RandomExpr(random, depth - 1)),
            1 => new Expr.Sub(left, RandomExpr(random, depth - 1)),
            2 => new Expr.Mul(left, RandomExpr(random, depth - 1), Implicit: random.Next(2) == 0),
            3 => new Expr.Div(left, RandomExpr(random, depth - 1)),
            4 => new Expr.Neg(left),
            _ => new Expr.Pow(left, random.Next(-2, 4)),
        };
    }

    // Fully parenthesized text; implicit products are written with a space, fractions as (a/b).
    private static string Print(Expr expr) => expr switch
    {
        Expr.Number n => n.Value.IsInteger ? n.Value.ToString() : $"({n.Value})",
        Expr.Symbol s => s.Value.Name,
        Expr.Add a => $"({Print(a.Left)} + {Print(a.Right)})",
        Expr.Sub d => $"({Print(d.Left)} - {Print(d.Right)})",
        Expr.Mul { Implicit: true } m => $"({Print(m.Left)} ({Print(m.Right)}))",
        Expr.Mul m => $"({Print(m.Left)} * {Print(m.Right)})",
        Expr.Div q => $"({Print(q.Left)} / {Print(q.Right)})",
        Expr.Neg n => $"(-{Print(n.Operand)})",
        Expr.Pow p => $"({Print(p.Base)})^({p.Exponent})",
        _ => throw new InvalidOperationException(),
    };
}
