namespace BlokLab.Algebra.Tests;

public class PolynomialArithmeticTests
{
    private const int Cases = 300;

    private static readonly Symbol X = new("x");
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol H1 = new("H1");

    private static readonly Polynomial PX = Polynomial.Of(X);
    private static readonly Polynomial PG1 = Polynomial.Of(G1);
    private static readonly Polynomial PH1 = Polynomial.Of(H1);

    private static Polynomial Term(BigRational coefficient, params (Symbol Symbol, int Exponent)[] factors) =>
        Polynomial.FromTerms([(Monomial.FromFactors(factors), coefficient)]);

    // Examples

    [Fact]
    public void Multiply_DifferenceOfSquares()
    {
        Polynomial product = (PX + 1) * (PX - 1);

        Assert.Equal(Term(1, (X, 2)) - 1, product);
        Assert.Equal("-1 + x^2", product.ToString());
    }

    [Fact]
    public void Pow_SquareOfSum()
    {
        Polynomial square = (PG1 + PH1).Pow(2);

        Assert.Equal(Term(1, (G1, 2)) + Term(2, (G1, 1), (H1, 1)) + Term(1, (H1, 2)), square);
    }

    [Fact]
    public void Add_CombinesLikeTermsAndDropsCancelled()
    {
        Polynomial a = PG1 + (2 * PH1) + 3;
        Polynomial b = (5 * PH1) - PG1 - 3;

        Assert.Equal(7 * PH1, a + b);
        Assert.Equal(Polynomial.Zero, a + -a);
    }

    [Fact]
    public void Subtract_IsAddingNegation()
    {
        Polynomial a = (3 * PG1) + 1;
        Polynomial b = PG1 + (2 * PH1);

        Assert.Equal((2 * PG1) - (2 * PH1) + 1, a - b);
        Assert.Equal(a + -b, a - b);
    }

    [Fact]
    public void Negate_FlipsAllSigns()
    {
        Polynomial p = PG1 - (new BigRational(1, 2) * PH1) + 4;

        Polynomial negated = -p;

        Assert.Equal(-PG1 + (new BigRational(1, 2) * PH1) - 4, negated);
        Assert.Equal(p, -negated);
        Assert.Equal(Polynomial.Zero, -Polynomial.Zero);
    }

    [Fact]
    public void ConstantOperators_WithIntAndBigRational()
    {
        Polynomial p = PX + 1;

        Assert.Equal(PX + 3, p + 2);
        Assert.Equal(PX + 3, 2 + p);
        Assert.Equal(PX, p - 1);
        Assert.Equal(-PX, 1 - p);
        Assert.Equal((2 * PX) + 2, p * 2);
        Assert.Equal((2 * PX) + 2, 2 * p);
        Assert.Equal((new BigRational(1, 2) * PX) + new BigRational(1, 2), new BigRational(1, 2) * p);
        Assert.Equal(Polynomial.Zero, p * 0);
        Assert.Equal(Polynomial.Zero, 0 * p);
        Assert.Same(p, p * 1);
    }

    [Fact]
    public void Multiply_ByZeroAndOne()
    {
        Polynomial p = (PG1 * PH1) + 5;

        Assert.Equal(Polynomial.Zero, p * Polynomial.Zero);
        Assert.Equal(Polynomial.Zero, Polynomial.Zero * p);
        Assert.Equal(p, p * Polynomial.One);
        Assert.Equal(p, Polynomial.One * p);
        Assert.Equal(3 * p, Polynomial.Constant(3) * p);
    }

    [Fact]
    public void Multiply_CancellingCrossTerms()
    {
        // (G1 + H1)(G1 - H1) = G1^2 - H1^2: the G1*H1 terms cancel.
        Polynomial product = (PG1 + PH1) * (PG1 - PH1);

        Assert.Equal(Term(1, (G1, 2)) - Term(1, (H1, 2)), product);
        Assert.Equal(2, product.Terms.Count);
    }

    [Fact]
    public void Pow_SmallExponents()
    {
        Polynomial p = PX + 1;

        Assert.Equal(Polynomial.One, p.Pow(0));
        Assert.Equal(Polynomial.One, Polynomial.Zero.Pow(0));
        Assert.Equal(p, p.Pow(1));
        Assert.Equal(Term(1, (X, 3)) + Term(3, (X, 2)) + (3 * PX) + 1, p.Pow(3));
        Assert.Equal(Polynomial.Zero, Polynomial.Zero.Pow(5));
    }

    [Fact]
    public void Pow_LargeExponent_HasBinomialCoefficients()
    {
        Polynomial power = (PX + 1).Pow(20);

        Assert.Equal(21, power.Terms.Count);
        for (int k = 0; k <= 20; k++)
        {
            Assert.Equal((BigRational)Binomial(20, k), power.Terms[k].Coefficient);
            Assert.Equal(k, power.Terms[k].Monomial.DegreeOf(X));
        }
    }

    [Fact]
    public void Pow_NegativeExponent_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PX.Pow(-1));
    }

    // Properties (300 random polynomials, fixed seed)

    [Fact]
    public void Add_And_Multiply_AreCommutativeAndAssociative()
    {
        Property.ForAll(20261210, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomPolynomial(r)), Size, c =>
        {
            Assert.Equal(c.A + c.B, c.B + c.A);
            Assert.Equal(c.A * c.B, c.B * c.A);
            Assert.Equal((c.A + c.B) + c.C, c.A + (c.B + c.C));
            Assert.Equal((c.A * c.B) * c.C, c.A * (c.B * c.C));
        });
    }

    [Fact]
    public void Multiply_DistributesOverAddAndSubtract()
    {
        Property.ForAll(20261211, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomPolynomial(r)), Size, c =>
        {
            Assert.Equal(c.A * (c.B + c.C), (c.A * c.B) + (c.A * c.C));
            Assert.Equal((c.A - c.B) * c.C, (c.A * c.C) - (c.B * c.C));
        });
    }

    [Fact]
    public void Subtract_SelfIsZero_AndUndoesAdd()
    {
        Property.ForAll(20261212, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomPolynomial(r)), Size, c =>
        {
            Assert.Equal(Polynomial.Zero, c.A - c.A);
            Assert.True((c.A - c.A).IsZero);
            Assert.Equal(c.A, (c.A + c.B) - c.B);
            Assert.Equal(c.A - c.B, -(c.B - c.A));
        });
    }

    [Fact]
    public void Pow_MatchesRepeatedMultiplication_AndConstantsAgree()
    {
        Property.ForAll(20261213, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomPolynomial(r), N: r.Next(0, 5), K: RandomRational(r)), c => Size((c.A, c.B, c.C)) + c.N, c =>
        {
            Polynomial repeated = Polynomial.One;
            for (int i = 0; i < c.N; i++)
            {
                repeated *= c.A;
            }

            Assert.Equal(repeated, c.A.Pow(c.N));
            Assert.Equal(c.A * Polynomial.Constant(c.K), c.A * c.K);
            Assert.Equal(c.A + Polynomial.Constant(c.K), c.A + c.K);
            Assert.Equal(Polynomial.Constant(c.K) - c.A, c.K - c.A);
        });
    }

    [Fact]
    public void Results_KeepCanonicalForm()
    {
        Property.ForAll(20261214, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomPolynomial(r)), Size, c =>
        {
            foreach (Polynomial p in new[] { c.A + c.B, c.A - c.B, c.A * c.B, -c.C, c.C.Pow(2) })
            {
                AssertCanonical(p);
            }
        });
    }

    // Generators and helpers

    private static readonly Symbol[] Pool = [G1, new("G2"), H1, new("K_p"), Symbol.S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 3)))),
             RandomRational(random))));

    private static BigRational RandomRational(Random random) => new(random.Next(-5, 6), random.Next(1, 4));

    private static int Size((Polynomial A, Polynomial B, Polynomial C) c) =>
        c.A.Terms.Count + c.B.Terms.Count + c.C.Terms.Count;

    private static void AssertCanonical(Polynomial p)
    {
        for (int i = 1; i < p.Terms.Count; i++)
        {
            Assert.True(p.Terms[i - 1].Monomial.CompareTo(p.Terms[i].Monomial) < 0, $"Terms of {p} are not strictly sorted.");
        }

        Assert.DoesNotContain(p.Terms, t => t.Coefficient.IsZero);
        Assert.Equal(p, Polynomial.FromTerms(p.Terms));
        Assert.Equal(Polynomial.FromTerms(p.Terms).GetHashCode(), p.GetHashCode());
    }

    private static System.Numerics.BigInteger Binomial(int n, int k)
    {
        System.Numerics.BigInteger result = 1;
        for (int i = 1; i <= k; i++)
        {
            result = result * (n - k + i) / i;
        }

        return result;
    }
}
