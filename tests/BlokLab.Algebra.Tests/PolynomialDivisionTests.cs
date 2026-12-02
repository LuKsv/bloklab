namespace BlokLab.Algebra.Tests;

public class PolynomialDivisionTests
{
    private static readonly Symbol X = new("x");
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol G2 = new("G2");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol S = Symbol.S;

    private static readonly Polynomial PX = Polynomial.Of(X);
    private static readonly Polynomial PG1 = Polynomial.Of(G1);
    private static readonly Polynomial PG2 = Polynomial.Of(G2);
    private static readonly Polynomial PH1 = Polynomial.Of(H1);
    private static readonly Polynomial PS = Polynomial.Of(S);

    // Exact division: examples

    [Fact]
    public void TryDivideExact_DifferenceOfSquaresByFactor()
    {
        Assert.True(Polynomial.TryDivideExact(PX.Pow(2) - 1, PX - 1, out Polynomial? quotient));

        Assert.Equal(PX + 1, quotient);
    }

    [Fact]
    public void TryDivideExact_ByCommonSymbol()
    {
        Assert.True(Polynomial.TryDivideExact((PG1 * PG2) + (PG1 * PH1), PG1, out Polynomial? quotient));

        Assert.Equal(PG2 + PH1, quotient);
    }

    [Fact]
    public void TryDivideExact_NonZeroRemainder_ReturnsFalse()
    {
        Assert.False(Polynomial.TryDivideExact(PX.Pow(2) + 1, PX + 1, out Polynomial? quotient));
        Assert.Null(quotient);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TryDivideExact_NotDivisible_ReturnsFalse(int caseIndex)
    {
        (Polynomial dividend, Polynomial divisor)[] cases =
        [
            (PG1 + 1, PG1),                       // a term divisor that does not divide every term
            (PX, PX.Pow(2) + 1),                  // the divisor has a higher degree
            ((PG1 * PH1) + 1, PG1 + PH1),         // coprime
            ((PS.Pow(2) * PG1) + PH1, PS + PG1),  // the leading coefficients divide, the rest does not
        ];

        Assert.False(Polynomial.TryDivideExact(cases[caseIndex].dividend, cases[caseIndex].divisor, out _));
    }

    [Fact]
    public void TryDivideExact_ByConstant_DividesCoefficients()
    {
        Assert.True(Polynomial.TryDivideExact((2 * PX) + 4, Polynomial.Constant(4), out Polynomial? quotient));

        Assert.Equal((new BigRational(1, 2) * PX) + 1, quotient);
    }

    [Fact]
    public void TryDivideExact_RationalCoefficients()
    {
        // (x/2 + 1/3)(3x - 1) / (3x - 1)
        Polynomial factor = (new BigRational(1, 2) * PX) + new BigRational(1, 3);

        Assert.True(Polynomial.TryDivideExact(factor * ((3 * PX) - 1), (3 * PX) - 1, out Polynomial? quotient));
        Assert.Equal(factor, quotient);
    }

    [Fact]
    public void TryDivideExact_MultivariateFactors()
    {
        // (1 + G1H1)(G2 + s^2) / (1 + G1H1)
        Polynomial a = 1 + (PG1 * PH1);
        Polynomial b = PG2 + PS.Pow(2);

        Assert.True(Polynomial.TryDivideExact(a * b, a, out Polynomial? q1));
        Assert.True(Polynomial.TryDivideExact(a * b, b, out Polynomial? q2));

        Assert.Equal(b, q1);
        Assert.Equal(a, q2);
    }

    [Fact]
    public void TryDivideExact_ZeroDividendAndSelf()
    {
        Polynomial p = (PG1 * PS) + 3;

        Assert.True(Polynomial.TryDivideExact(Polynomial.Zero, p, out Polynomial? zero));
        Assert.True(Polynomial.TryDivideExact(p, p, out Polynomial? one));

        Assert.Equal(Polynomial.Zero, zero);
        Assert.Equal(Polynomial.One, one);
    }

    [Fact]
    public void TryDivideExact_ByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => Polynomial.TryDivideExact(PX, Polynomial.Zero, out _));
    }

    // Pseudo-remainder: examples

    [Fact]
    public void PseudoRemainder_OneVariable()
    {
        // 2^2 * (x^2 + 1) = (2x + 1)(2x - 1) + 5
        Assert.Equal(Polynomial.Constant(5), Polynomial.PseudoRemainder(PX.Pow(2) + 1, (2 * PX) + 1, X));
    }

    [Fact]
    public void PseudoRemainder_Divisible_IsZero()
    {
        Assert.Equal(Polynomial.Zero, Polynomial.PseudoRemainder(PX.Pow(2) - 1, PX - 1, X));
    }

    [Fact]
    public void PseudoRemainder_LowerDegree_ReturnsDividend()
    {
        Polynomial dividend = PX + PG1;

        Assert.Equal(dividend, Polynomial.PseudoRemainder(dividend, PX.Pow(2), X));
    }

    [Fact]
    public void PseudoRemainder_SymbolicLeadingCoefficient_NeedsNoFractions()
    {
        // prem(s^2, G1*s + 1, s) = G1^2*s^2 mod (G1*s + 1) = 1
        Assert.Equal(Polynomial.One, Polynomial.PseudoRemainder(PS.Pow(2), (PG1 * PS) + 1, S));
    }

    [Fact]
    public void PseudoRemainder_ByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => Polynomial.PseudoRemainder(PX, Polynomial.Zero, X));
    }

    // Properties

    [Fact]
    public void TryDivideExact_ProductByFactor_ReturnsOtherFactor()
    {
        Property.ForAll(20261221, 200, r => (A: RandomPolynomial(r), B: RandomNonZeroPolynomial(r)), c => c.A.Terms.Count + c.B.Terms.Count, c =>
        {
            Assert.True(Polynomial.TryDivideExact(c.A * c.B, c.B, out Polynomial? quotient), $"({c.A})*({c.B}) is not divisible by {c.B}");
            Assert.Equal(c.A, quotient);
            AssertCanonical(quotient);
        });
    }

    [Fact]
    public void TryDivideExact_WhenItSucceeds_QuotientTimesDivisorIsDividend()
    {
        Property.ForAll(20261222, 200, r => (A: RandomPolynomial(r), B: RandomNonZeroPolynomial(r)), c => c.A.Terms.Count + c.B.Terms.Count, c =>
        {
            // Random pairs are mostly not divisible; whatever the answer, it must be consistent.
            if (Polynomial.TryDivideExact(c.A, c.B, out Polynomial? quotient))
            {
                Assert.Equal(c.A, quotient * c.B);
            }

            Assert.True(Polynomial.TryDivideExact(c.A * c.B + c.B, c.B, out Polynomial? plusOne));
            Assert.Equal(c.A + 1, plusOne);
        });
    }

    [Fact]
    public void PseudoRemainder_HasLowerDegree_AndDifferenceIsDivisible()
    {
        Property.ForAll(20261223, 200, r => (A: RandomPolynomial(r), B: RandomNonZeroPolynomial(r), X: Pool[r.Next(Pool.Length)]), c => c.A.Terms.Count + c.B.Terms.Count, c =>
        {
            Polynomial remainder = Polynomial.PseudoRemainder(c.A, c.B, c.X);
            int n = c.A.Degree(c.X);
            int m = c.B.Degree(c.X);
            if (n < m)
            {
                Assert.Equal(c.A, remainder);
                return;
            }

            Assert.True(remainder.Degree(c.X) < m || (m == 0 && remainder.IsZero), $"prem has degree {remainder.Degree(c.X)}, divisor {m}");

            // lc(b)^(n-m+1) * a - prem is a multiple of b.
            Polynomial scaled = c.B.LeadingCoefficient(c.X).Pow(n - m + 1) * c.A;
            Assert.True(Polynomial.TryDivideExact(scaled - remainder, c.B, out _), $"lc^k*a - prem is not divisible by {c.B}");
        });
    }

    // Generators and helpers

    private static readonly Symbol[] Pool = [G1, G2, H1, S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 3)))),
             new BigRational(random.Next(-5, 6), random.Next(1, 3)))));

    private static Polynomial RandomNonZeroPolynomial(Random random)
    {
        Polynomial p = RandomPolynomial(random);
        return p.IsZero ? Polynomial.Of(Pool[random.Next(Pool.Length)]) + 1 : p;
    }

    private static void AssertCanonical(Polynomial p)
    {
        for (int i = 1; i < p.Terms.Count; i++)
        {
            Assert.True(p.Terms[i - 1].Monomial.CompareTo(p.Terms[i].Monomial) < 0, $"Terms of {p} are not strictly sorted.");
        }

        Assert.DoesNotContain(p.Terms, t => t.Coefficient.IsZero);
    }
}
