using BlokLab.Algebra.Parsing;

namespace BlokLab.Algebra.Tests.Parsing;

public class ExprTests
{
    private static readonly Symbol SymS = Symbol.S;
    private static readonly Symbol SymK = new("K");
    private static readonly Symbol SymT = new("T");
    private static readonly Symbol SymG1 = new("G1");
    private static readonly Symbol SymH1 = new("H1");

    private static readonly RationalFunction S = RationalFunction.Of(SymS);
    private static readonly RationalFunction K = RationalFunction.Of(SymK);
    private static readonly RationalFunction T = RationalFunction.Of(SymT);
    private static readonly RationalFunction G1 = RationalFunction.Of(SymG1);
    private static readonly RationalFunction H1 = RationalFunction.Of(SymH1);

    private static Expr N(long value, long denominator = 1) => new Expr.Number(new BigRational(value, denominator));

    private static Expr V(Symbol symbol) => new Expr.Symbol(symbol);

    // Hand-built trees

    [Fact]
    public void FirstOrderLag()
    {
        // K/(T*s+1)
        Expr expr = new Expr.Div(V(SymK), new Expr.Add(new Expr.Mul(V(SymT), V(SymS)), N(1)));

        Assert.Equal(K / ((T * S) + 1), expr.ToRationalFunction());
    }

    [Fact]
    public void ClosedLoop_WithImplicitProducts()
    {
        // G1/(1 + G1H1), with G1H1 written without a sign.
        Expr expr = new Expr.Div(V(SymG1), new Expr.Add(N(1), new Expr.Mul(V(SymG1), V(SymH1), Implicit: true)));

        Assert.Equal(G1 / (1 + (G1 * H1)), expr.ToRationalFunction());
    }

    [Fact]
    public void Subtraction_Negation_AndFractions()
    {
        // -(s - 1/2) * 2 = 1 - 2s
        Expr expr = new Expr.Mul(new Expr.Neg(new Expr.Sub(V(SymS), N(1, 2))), N(2));

        Assert.Equal(1 - (2 * S), expr.ToRationalFunction());
    }

    [Fact]
    public void Power_PositiveZeroNegative()
    {
        Expr sPlus1 = new Expr.Add(V(SymS), N(1));

        Assert.Equal((S + 1).Pow(2), new Expr.Pow(sPlus1, 2).ToRationalFunction());
        Assert.Equal(RationalFunction.One, new Expr.Pow(sPlus1, 0).ToRationalFunction());
        Assert.Equal(1 / (S + 1), new Expr.Pow(sPlus1, -1).ToRationalFunction());
        Assert.Equal(1 / S.Pow(3), new Expr.Pow(V(SymS), -3).ToRationalFunction());
    }

    [Fact]
    public void SecondOrderSystem()
    {
        // ω_n^2/(s^2 + 2ζω_n s + ω_n^2)
        Symbol omega = new("ω_n");
        Symbol zeta = new("ζ");
        Expr wn2 = new Expr.Pow(V(omega), 2);
        Expr middle = new Expr.Mul(new Expr.Mul(new Expr.Mul(N(2), V(zeta), Implicit: true), V(omega), Implicit: true), V(SymS), Implicit: true);
        Expr expr = new Expr.Div(wn2, new Expr.Add(new Expr.Add(new Expr.Pow(V(SymS), 2), middle), wn2));

        RationalFunction w = RationalFunction.Of(omega);
        RationalFunction z = RationalFunction.Of(zeta);
        Assert.Equal(w.Pow(2) / (S.Pow(2) + (2 * z * w * S) + w.Pow(2)), expr.ToRationalFunction());
    }

    [Fact]
    public void DivisionByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => new Expr.Div(V(SymS), N(0)).ToRationalFunction());
        Assert.Throws<DivideByZeroException>(() => new Expr.Div(N(1), new Expr.Sub(V(SymS), V(SymS))).ToRationalFunction());
        Assert.Throws<DivideByZeroException>(() => new Expr.Pow(N(0), -1).ToRationalFunction());
    }

    // Symbols

    [Fact]
    public void Symbols_DistinctInSymbolOrder()
    {
        // s*H1 + K*G1 + G1/s
        Expr expr = new Expr.Add(
            new Expr.Add(new Expr.Mul(V(SymS), V(SymH1)), new Expr.Mul(V(SymK), V(SymG1))),
            new Expr.Div(V(SymG1), new Expr.Neg(new Expr.Pow(V(SymS), -1))));

        Assert.Equal([SymG1, SymH1, SymK, SymS], expr.Symbols());
        Assert.Empty(N(5).Symbols());
    }

    // Records: positions, flags, equality

    [Fact]
    public void Position_And_ImplicitFlag_AreKept()
    {
        var product = new Expr.Mul(N(2), V(SymS), Implicit: true) { Position = 4 };

        Assert.Equal(4, product.Position);
        Assert.True(product.Implicit);
        Assert.False(new Expr.Mul(N(2), V(SymS)).Implicit);
        Assert.Equal(0, N(1).Position);
    }

    [Fact]
    public void Equality_IsStructural()
    {
        Assert.Equal(new Expr.Add(V(SymS), N(1)), new Expr.Add(V(SymS), N(1)));
        Assert.NotEqual<Expr>(new Expr.Add(V(SymS), N(1)), new Expr.Sub(V(SymS), N(1)));
        Assert.NotEqual(new Expr.Mul(N(2), V(SymS), Implicit: true), new Expr.Mul(N(2), V(SymS)));
        Assert.NotEqual(V(SymS) with { Position = 1 }, V(SymS));
    }

    [Fact]
    public void Binary_NullOperand_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Expr.Add(null!, N(1)));
        Assert.Throws<ArgumentNullException>(() => new Expr.Div(N(1), null!));
    }

    // Property: the rational function has the same value as the tree evaluated with numbers.

    [Fact]
    public void ToRationalFunction_AgreesWithNumericEvaluation()
    {
        Property.ForAll(20261240, 300, r => (Expr: RandomExpr(r, 4), Point: RandomPoint(r)), c => Size(c.Expr), c =>
        {
            // Second method: evaluate the tree directly with exact numbers.
            if (!TryEvaluate(c.Expr, c.Point, out BigRational expected))
            {
                return;
            }

            RationalFunction f;
            try
            {
                f = c.Expr.ToRationalFunction();
            }
            catch (DivideByZeroException)
            {
                // A sub-expression is identically zero; then a direct evaluation must divide by zero too.
                Assert.Fail($"{c.Expr} evaluates to {expected} at a point but has no rational function.");
                return;
            }

            if (f.Denominator.Evaluate(c.Point).IsZero)
            {
                return;
            }

            Assert.Equal(expected, f.Evaluate(c.Point));
        });
    }

    // Generators and helpers

    private static readonly Symbol[] Pool = [SymG1, SymH1, SymS];

    private static Expr RandomExpr(Random random, int depth)
    {
        if (depth == 0 || random.Next(4) == 0)
        {
            return random.Next(2) == 0 ? N(random.Next(-3, 4), random.Next(1, 3)) : V(Pool[random.Next(Pool.Length)]);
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

    private static Dictionary<Symbol, BigRational> RandomPoint(Random random) =>
        Pool.ToDictionary(s => s, _ => new BigRational(random.Next(-50, 51), random.Next(1, 20)));

    private static bool TryEvaluate(Expr expr, Dictionary<Symbol, BigRational> point, out BigRational value)
    {
        value = BigRational.Zero;
        switch (expr)
        {
            case Expr.Number n:
                value = n.Value;
                return true;
            case Expr.Symbol s:
                value = point[s.Value];
                return true;
            case Expr.Neg n when TryEvaluate(n.Operand, point, out BigRational operand):
                value = -operand;
                return true;
            case Expr.Pow p when TryEvaluate(p.Base, point, out BigRational b):
                if (b.IsZero && p.Exponent < 0)
                {
                    return false;
                }

                value = b.Pow(p.Exponent);
                return true;
            case Expr.Binary bin when TryEvaluate(bin.Left, point, out BigRational l) && TryEvaluate(bin.Right, point, out BigRational r):
                switch (bin)
                {
                    case Expr.Add:
                        value = l + r;
                        return true;
                    case Expr.Sub:
                        value = l - r;
                        return true;
                    case Expr.Mul:
                        value = l * r;
                        return true;
                    case Expr.Div when !r.IsZero:
                        value = l / r;
                        return true;
                    default:
                        return false;
                }

            default:
                return false;
        }
    }

    private static int Size(Expr expr) => expr switch
    {
        Expr.Binary b => 1 + Size(b.Left) + Size(b.Right),
        Expr.Neg n => 1 + Size(n.Operand),
        Expr.Pow p => 1 + Size(p.Base),
        _ => 1,
    };
}
