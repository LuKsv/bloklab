namespace BlokLab.Algebra.Tests;

public class RationalFunctionArithmeticTests
{
    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);
    private static readonly RationalFunction G = RationalFunction.Of(new Symbol("G"));
    private static readonly RationalFunction H = RationalFunction.Of(new Symbol("H"));
    private static readonly RationalFunction G1 = RationalFunction.Of(new Symbol("G1"));
    private static readonly RationalFunction G2 = RationalFunction.Of(new Symbol("G2"));
    private static readonly RationalFunction H1 = RationalFunction.Of(new Symbol("H1"));

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    private static RationalFunction F(Polynomial numerator, Polynomial denominator) => new(numerator, denominator);

    // Examples from the plan

    [Fact]
    public void Add_PartialFractions()
    {
        RationalFunction sum = (1 / (S + 1)) + (1 / (S + 2));

        Assert.Equal(F((2 * PS) + 3, PS.Pow(2) + (3 * PS) + 2), sum);
    }

    [Fact]
    public void Mul_ByInversePower_ClosedLoop()
    {
        Assert.Equal(G / (1 + (G * H)), G * (1 + (G * H)).Pow(-1));
        Assert.Equal(F(G.Numerator, 1 + (G.Numerator * H.Numerator)), G * (1 + (G * H)).Pow(-1));
    }

    // Addition and subtraction

    [Fact]
    public void Add_CommonDenominator_UsesLcm()
    {
        // 1/(s(s+1)) + 1/(s+1) = (1 + s)/(s(s+1)) = 1/s
        RationalFunction sum = (1 / (S * (S + 1))) + (1 / (S + 1));

        Assert.Equal(1 / S, sum);
    }

    [Fact]
    public void Add_Cancelling_GivesZero()
    {
        RationalFunction f = G1 / (1 - (G1 * H1));

        Assert.Equal(RationalFunction.Zero, f - f);
        Assert.Equal(RationalFunction.Zero, f + -f);
        Assert.Equal(f, f + RationalFunction.Zero);
        Assert.Equal(f, RationalFunction.Zero + f);
    }

    [Fact]
    public void Sub_FeedbackFormula()
    {
        // 1 - G/(1 + GH) = (1 + GH - G)/(1 + GH)
        Polynomial g = G.Numerator;
        Polynomial h = H.Numerator;

        Assert.Equal(F(1 + (g * h) - g, 1 + (g * h)), 1 - (G / (1 + (G * H))));
    }

    // Multiplication and division

    [Fact]
    public void Mul_CrossCancellation()
    {
        // (s+1)/(s+2) · (s+2)/(s+3) = (s+1)/(s+3)
        Assert.Equal((S + 1) / (S + 3), (S + 1) / (S + 2) * ((S + 2) / (S + 3)));
    }

    [Fact]
    public void Div_SeriesAndFeedback()
    {
        // G1 G2 / (1 + G1 G2 H1) built step by step.
        RationalFunction forward = G1 * G2;
        RationalFunction closed = forward / (1 + (forward * H1));
        Polynomial g1 = G1.Numerator;
        Polynomial g2 = G2.Numerator;
        Polynomial h1 = H1.Numerator;

        Assert.Equal(F(g1 * g2, 1 + (g1 * g2 * h1)), closed);
    }

    [Fact]
    public void Div_ByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => G / RationalFunction.Zero);
        Assert.Throws<DivideByZeroException>(() => RationalFunction.Zero.Inverse());
        Assert.Throws<DivideByZeroException>(() => RationalFunction.Zero.Pow(-1));
    }

    [Fact]
    public void Mul_ByZero_IsZero()
    {
        Assert.Equal(RationalFunction.Zero, G * RationalFunction.Zero);
        Assert.Equal(RationalFunction.Zero, RationalFunction.Zero / G);
    }

    // Negate, inverse, powers

    [Fact]
    public void Negate_And_Inverse()
    {
        RationalFunction f = (S + 1) / ((2 * S) + 3);

        Assert.Equal(F(-PS - 1, (2 * PS) + 3), f.Negate());
        Assert.Equal(f.Negate(), -f);
        Assert.Equal(F((2 * PS) + 3, PS + 1), f.Inverse());

        // The inverse moves the sign to the numerator: 1/(1 - s) = -1/(s - 1).
        RationalFunction inverse = (1 - S).Inverse();
        Assert.Equal(Polynomial.Constant(-1), inverse.Numerator);
        Assert.Equal(PS - 1, inverse.Denominator);
    }

    [Fact]
    public void Pow_PositiveZeroNegative()
    {
        RationalFunction f = (S + 1) / (S + 2);

        Assert.Equal(f * f * f, f.Pow(3));
        Assert.Equal(RationalFunction.One, f.Pow(0));
        Assert.Equal(RationalFunction.One, RationalFunction.Zero.Pow(0));
        Assert.Equal((S + 2).Pow(2) / (S + 1).Pow(2), f.Pow(-2));
        Assert.Equal(f, f.Pow(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => f.Pow(int.MinValue));
    }

    // Mixed operands

    [Fact]
    public void Operations_WithPolynomialBigRationalAndInt()
    {
        RationalFunction f = 1 / (S + 1);

        Assert.Equal(F(PS + 2, PS + 1), f + 1);
        Assert.Equal(F(PS + 2, PS + 1), 1 + f);
        Assert.Equal(F(Polynomial.One, (2 * PS) + 2), f * R(1, 2));
        Assert.Equal(F(Polynomial.One, (2 * PS) + 2), f / 2);
        Assert.Equal(F(PS, PS + 1), PS * f);
        Assert.Equal(F(-PS, PS + 1), f - 1);
        Assert.Equal(RationalFunction.One, f * (PS + 1));
        Assert.Equal(F(Polynomial.Constant(3), PS), R(3) / S);
    }

    // Properties (200 random cases)

    [Fact]
    public void Mul_ByInverse_IsOne()
    {
        Property.ForAll(20261234, 200, r => (A: RandomNonZeroPolynomial(r), B: RandomNonZeroPolynomial(r)), Size, c =>
        {
            RationalFunction f = F(c.A, c.B);

            Assert.Equal(RationalFunction.One, f * F(c.B, c.A));
            Assert.Equal(RationalFunction.One, f * f.Inverse());
            Assert.Equal(RationalFunction.One, f / f);
        });
    }

    [Fact]
    public void Add_ThenSubtract_GivesBack()
    {
        Property.ForAll(20261235, 200, r => (A: RandomFunction(r), B: RandomFunction(r)), c => Size2(c.A) + Size2(c.B), c =>
        {
            Assert.Equal(c.A, c.A + c.B - c.B);
            Assert.Equal(c.A + c.B, c.B + c.A);
        });
    }

    [Fact]
    public void Operations_AgreeWithCrossMultiplication()
    {
        Property.ForAll(20261236, 200, r => (A: RandomFunction(r), B: RandomFunction(r)), c => Size2(c.A) + Size2(c.B), c =>
        {
            // Second method: the textbook definitions with plain polynomial arithmetic, normalized by the constructor.
            Polynomial a = c.A.Numerator, b = c.A.Denominator, x = c.B.Numerator, y = c.B.Denominator;

            Assert.Equal(F((a * y) + (x * b), b * y), c.A + c.B);
            Assert.Equal(F((a * y) - (x * b), b * y), c.A - c.B);
            Assert.Equal(F(a * x, b * y), c.A * c.B);
            if (!c.B.IsZero)
            {
                Assert.Equal(F(a * y, b * x), c.A / c.B);
            }
        });
    }

    [Fact]
    public void Distributive_And_PowerLaws()
    {
        Property.ForAll(20261237, 200, r => (A: RandomFunction(r), B: RandomFunction(r), C: RandomFunction(r)), c => Size2(c.A) + Size2(c.B) + Size2(c.C), c =>
        {
            Assert.Equal((c.A * c.C) + (c.B * c.C), (c.A + c.B) * c.C);
            Assert.Equal(c.A.Pow(2) * c.B.Pow(2), (c.A * c.B).Pow(2));
            if (!c.A.IsZero)
            {
                Assert.Equal(c.A.Pow(2), c.A.Pow(3) * c.A.Pow(-1));
            }
        });
    }

    // Generators: polynomials in G1, H1, s with small degree and coefficients.

    private static readonly Symbol[] Pool = [new("G1"), new("H1"), Symbol.S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 4)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], 1))),
             new BigRational(random.Next(-4, 5), random.Next(1, 3)))));

    private static Polynomial RandomNonZeroPolynomial(Random random)
    {
        Polynomial p = RandomPolynomial(random);
        return p.IsZero ? Polynomial.Of(Pool[random.Next(Pool.Length)]) + 1 : p;
    }

    private static RationalFunction RandomFunction(Random random) => F(RandomPolynomial(random), RandomNonZeroPolynomial(random));

    private static int Size((Polynomial A, Polynomial B) c) => c.A.Terms.Count + c.B.Terms.Count;

    private static int Size2(RationalFunction f) => f.Numerator.Terms.Count + f.Denominator.Terms.Count;
}
