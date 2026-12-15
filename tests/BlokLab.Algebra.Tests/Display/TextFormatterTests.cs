using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class TextFormatterTests
{
    private static readonly Symbol SymS = Symbol.S;
    private static readonly Symbol SymG1 = new("G1");
    private static readonly Symbol SymG2 = new("G2");
    private static readonly Symbol SymH1 = new("H1");

    private static readonly Polynomial PS = Polynomial.Of(SymS);
    private static readonly Polynomial PG1 = Polynomial.Of(SymG1);
    private static readonly Polynomial PG2 = Polynomial.Of(SymG2);
    private static readonly Polynomial PH1 = Polynomial.Of(SymH1);

    private static readonly MathNode A = new MathNode.Symbol("a");
    private static readonly MathNode B = new MathNode.Symbol("b");
    private static readonly MathNode C = new MathNode.Symbol("c");

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    private static string Rational(Polynomial numerator, Polynomial denominator) =>
        TextFormatter.Format(DisplayBuilder.FromRational(new RationalFunction(numerator, denominator)));

    private static string Typed(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return TextFormatter.Format(DisplayBuilder.FromExpr(result.Value));
    }

    private static RationalFunction ParseBack(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, $"The parser rejected \"{text}\": {string.Join("; ", result.Errors.Select(e => e.Message))}");
        return result.Value!.ToRationalFunction();
    }

    // Examples from the plan

    [Fact]
    public void Format_FeedbackLoop_UsesExplicitProductsAndParenthesizedDenominator()
    {
        Assert.Equal("G1*G2/(1 + G1*G2*H1)", Rational(PG1 * PG2, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_PolynomialInS_DecreasingPowersWithCarets()
    {
        Assert.Equal("s^2 + 2*s + 4", TextFormatter.Format(DisplayBuilder.FromPolynomial(PS.Pow(2) + (2 * PS) + 4)));
    }

    [Fact]
    public void Format_SymbolWithSubscript_UsesUnderscore()
    {
        Assert.Equal("K_p", TextFormatter.Format(FromSymbol(new Symbol("K_p"))));
    }

    // Results (docs/MATH.md §7)

    [Fact]
    public void Format_NegativeNumerator_MinusBeforeFraction()
    {
        Assert.Equal("-H1/(1 + G1*G2*H1)", Rational(-PH1, 1 + (PG1 * PG2 * PH1)));
    }

    [Fact]
    public void Format_PositiveFeedback_SubtractionInDenominator()
    {
        Assert.Equal("G1/(1 - G1*H1)", Rational(PG1, 1 - (PG1 * PH1)));
    }

    [Fact]
    public void Format_NumeratorSum_InParentheses()
    {
        Assert.Equal("(G1 + G2)/(1 + G1*H1 + G2*H1)", Rational(PG1 + PG2, 1 + (PG1 * PH1) + (PG2 * PH1)));
    }

    [Fact]
    public void Format_ProductDenominator_InParentheses()
    {
        Assert.Equal("1/(2*H1)", Rational(Polynomial.One, 2 * PH1));
    }

    [Fact]
    public void Format_SumCoefficientOfS_InParentheses()
    {
        Polynomial t1 = Polynomial.Of(new Symbol("T1"));
        Polynomial t2 = Polynomial.Of(new Symbol("T2"));
        Assert.Equal("(T1 + T2)*s + 1", TextFormatter.Format(DisplayBuilder.FromPolynomial(((t1 + t2) * PS) + 1)));
    }

    [Fact]
    public void Format_FractionCoefficient_BeforeSymbol()
    {
        Assert.Equal("-3/4 + 1/2*G1", TextFormatter.Format(DisplayBuilder.FromPolynomial((R(1, 2) * PG1) - R(3, 4))));
    }

    [Theory]
    [InlineData("G1", "G1")]
    [InlineData("G10", "G10")]
    [InlineData("K_p", "K_p")]
    [InlineData("G_z1", "G_z1")]
    [InlineData("H2_a", "H2_a")]
    [InlineData("ω_n", "ω_n")]
    [InlineData("s", "s")]
    public void Format_Symbol_GivesItsName(string name, string expected)
    {
        Assert.Equal(expected, TextFormatter.Format(FromSymbol(new Symbol(name))));
    }

    // Numbers

    [Theory]
    [InlineData(0, 1, "0")]
    [InlineData(7, 1, "7")]
    [InlineData(1, 2, "0.5")]
    [InlineData(11, 4, "2.75")]
    [InlineData(1, 20, "0.05")]
    [InlineData(1001, 1000, "1.001")]
    public void Format_DecimalNumber_UsesDecimalPoint(long numerator, long denominator, string expected)
    {
        Assert.Equal(expected, TextFormatter.Format(new Number(R(numerator, denominator), NumberStyle.Decimal)));
    }

    [Fact]
    public void Format_FractionNumberInDenominator_InParentheses()
    {
        Assert.Equal("1/(3/4)", TextFormatter.Format(new Fraction(new Number(1), new Number(R(3, 4)))));
    }

    [Fact]
    public void Format_FractionNumberAsBase_InParentheses()
    {
        Assert.Equal("(1/2)^2", TextFormatter.Format(new Power(new Number(R(1, 2)), new Number(2))));
    }

    // Precedence

    [Fact]
    public void Format_FractionInDenominator_InParentheses()
    {
        Assert.Equal("a/(b/c)", TextFormatter.Format(new Fraction(A, new Fraction(B, C))));
    }

    [Fact]
    public void Format_FractionInNumerator_NoParentheses()
    {
        Assert.Equal("a/b/c", TextFormatter.Format(new Fraction(new Fraction(A, B), C)));
    }

    [Fact]
    public void Format_FractionAsLaterFactor_InParentheses()
    {
        Assert.Equal("a*(b/c)", TextFormatter.Format(ProductOf(A, new Fraction(B, C))));
    }

    [Fact]
    public void Format_NegationAsFactor_InParentheses()
    {
        Assert.Equal("(-a)*b", TextFormatter.Format(ProductOf(Negate(A), B)));
    }

    [Fact]
    public void Format_SubtractedNegation_InParentheses()
    {
        Assert.Equal("a - (-b)", TextFormatter.Format(SumOf(Plus(A), Minus(Negate(B)))));
    }

    [Fact]
    public void Format_PowerOfPower_InParentheses()
    {
        Assert.Equal("(s^2)^3", TextFormatter.Format(new Power(new Power(new MathNode.Symbol("s"), new Number(2)), new Number(3))));
    }

    [Fact]
    public void Format_NegativeExponent_InParentheses()
    {
        Assert.Equal("s^(-1)", TextFormatter.Format(new Power(new MathNode.Symbol("s"), FromNumber(-1))));
    }

    [Fact]
    public void Format_Equation_SidesWithEqualsSigns()
    {
        Assert.Equal("Y = G1*U", TextFormatter.Format(EquationOf(new MathNode.Symbol("Y"), ProductOf(new MathNode.Symbol("G", "1"), new MathNode.Symbol("U")))));
    }

    // Typed formulas keep their shape

    [Theory]
    [InlineData("1/(s+2)", "1/(s + 2)")]
    [InlineData("K/(Ts+1)", "K/(T*s + 1)")]
    [InlineData("10/(s(s+1))", "10/(s*(s + 1))")]
    [InlineData("0,5s", "0.5*s")]
    [InlineData("-K_p(s+1)^2", "-K_p*(s + 1)^2")]
    [InlineData("ω_n²/(s² + 2ζω_n s + ω_n²)", "ω_n^2/(s^2 + 2*ζ*ω_n*s + ω_n^2)")]
    [InlineData("a - (b - c)", "a - (b - c)")]
    [InlineData("1/2s", "1/(2*s)")]
    public void Format_TypedFormula_KeepsStructure(string typed, string expected)
    {
        Assert.Equal(expected, Typed(typed));
    }

    // Round trips

    [Fact]
    public void Format_RandomRationalFunctions_ParseBackToEquivalentFunction()
    {
        Property.ForAll(20261301, 200, RandomFunction, Size, f =>
        {
            string text = TextFormatter.Format(DisplayBuilder.FromRational(f));
            Assert.True(RationalFunction.IsEquivalent(f, ParseBack(text)), $"\"{text}\" does not read back as {f}.");
        });
    }

    [Fact]
    public void Format_RandomTypedFormulas_ParseBackToEquivalentFunction()
    {
        Property.ForAll(20261302, 300, RandomValidExpr, ExprSize, e =>
        {
            string text = TextFormatter.Format(DisplayBuilder.FromExpr(e));
            RationalFunction parsed = ParseBack(text);
            Assert.True(RationalFunction.IsEquivalent(e.ToRationalFunction(), parsed), $"\"{text}\" does not read back as the typed formula.");
        });
    }

    // Generators

    private static readonly Symbol[] Pool = [SymG1, SymH1, new("K_p"), new("G_z1"), new("H2_a"), new("ω_n"), new("G10"), SymS];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 4)))),
             new BigRational(random.Next(-6, 7), random.Next(1, 4)))));

    private static RationalFunction RandomFunction(Random random)
    {
        Polynomial denominator = RandomPolynomial(random);
        return new RationalFunction(RandomPolynomial(random), denominator.IsZero ? PS + 1 : denominator);
    }

    private static int Size(RationalFunction f) => f.Numerator.Terms.Count + f.Denominator.Terms.Count;

    private static Expr RandomValidExpr(Random random)
    {
        while (true)
        {
            Expr expr = RandomExpr(random, depth: 4);
            try
            {
                _ = expr.ToRationalFunction();
                return expr;
            }
            catch (DivideByZeroException)
            {
                // Try another one.
            }
        }
    }

    private static Expr RandomExpr(Random random, int depth)
    {
        int kind = depth == 0 ? random.Next(2) : random.Next(9);
        return kind switch
        {
            0 => new Expr.Number(random.Next(3) == 0 ? new BigRational(random.Next(0, 40), 4) : random.Next(0, 10)),
            1 => new Expr.Symbol(Pool[random.Next(Pool.Length)]),
            2 => new Expr.Add(RandomExpr(random, depth - 1), RandomExpr(random, depth - 1)),
            3 => new Expr.Sub(RandomExpr(random, depth - 1), RandomExpr(random, depth - 1)),
            4 => new Expr.Mul(RandomExpr(random, depth - 1), RandomExpr(random, depth - 1), Implicit: random.Next(2) == 0),
            5 => new Expr.Div(RandomExpr(random, depth - 1), RandomExpr(random, depth - 1)),
            6 => new Expr.Neg(RandomExpr(random, depth - 1)),
            _ => new Expr.Pow(RandomExpr(random, depth - 1), random.Next(-2, 4)),
        };
    }

    private static int ExprSize(Expr expr) => expr switch
    {
        Expr.Binary b => 1 + ExprSize(b.Left) + ExprSize(b.Right),
        Expr.Neg n => 1 + ExprSize(n.Operand),
        Expr.Pow p => 1 + ExprSize(p.Base),
        _ => 1,
    };
}
