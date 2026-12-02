namespace BlokLab.Algebra.Tests;

public class PolynomialGcdTests
{
    private static readonly Symbol S = Symbol.S;
    private static readonly Polynomial PS = Polynomial.Of(S);

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    // Examples from the plan

    [Fact]
    public void Gcd_CommonLinearFactor()
    {
        Polynomial gcd = Polynomial.Gcd((PS + 1) * (PS + 2), (PS + 1) * (PS + 3));

        Assert.Equal(PS + 1, gcd);
    }

    [Fact]
    public void Gcd_Coprime_IsOne()
    {
        Assert.Equal(Polynomial.One, Polynomial.Gcd(PS.Pow(2) + 1, PS + 1));
    }

    // More examples

    [Fact]
    public void Gcd_RepeatedAndHigherDegreeFactors()
    {
        Polynomial common = (PS.Pow(2) + PS + 1) * (PS - 2).Pow(2);

        Polynomial gcd = Polynomial.Gcd(common * (PS + 5), common * (PS.Pow(3) - 7));

        Assert.Equal(common, gcd);
    }

    [Fact]
    public void Gcd_OneDividesTheOther_IsTheSmaller()
    {
        Polynomial small = (2 * PS) + 1;

        Assert.Equal(small, Polynomial.Gcd(small * (PS.Pow(2) - 3), small));
        Assert.Equal(small, Polynomial.Gcd(small, small * (PS.Pow(2) - 3)));
    }

    [Fact]
    public void Gcd_RationalCoefficients_ResultIsPrimitive()
    {
        // (s/2 + 1/3) = (3s + 2)/6, so the gcd in primitive form is 3s + 2.
        Polynomial factor = (R(1, 2) * PS) + R(1, 3);

        Polynomial gcd = Polynomial.Gcd(factor * (PS - 1), R(5, 7) * factor * (PS + 4));

        Assert.Equal((3 * PS) + 2, gcd);
    }

    [Fact]
    public void Gcd_NegativeLeadingCoefficients_NormalizedSign()
    {
        Polynomial gcd = Polynomial.Gcd(-((PS - 1) * (PS + 2)), (1 - PS) * (PS + 7));

        Assert.Equal(PS - 1, gcd);
    }

    [Fact]
    public void Gcd_WithZeroAndConstants()
    {
        Polynomial p = (-2 * PS) + 4;

        Assert.Equal(Polynomial.Zero, Polynomial.Gcd(Polynomial.Zero, Polynomial.Zero));
        Assert.Equal(PS - 2, Polynomial.Gcd(p, Polynomial.Zero));
        Assert.Equal(PS - 2, Polynomial.Gcd(Polynomial.Zero, p));
        Assert.Equal(Polynomial.One, Polynomial.Gcd(p, Polynomial.Constant(6)));
        Assert.Equal(Polynomial.One, Polynomial.Gcd(Polynomial.Constant(R(-1, 2)), p));
        Assert.Equal(Polynomial.One, Polynomial.Gcd(Polynomial.Constant(3), Polynomial.Zero));
    }

    [Fact]
    public void Gcd_OtherVariableName_Works()
    {
        Polynomial x = Polynomial.Of(new Symbol("x"));

        // The sign rule of docs/MATH.md §7 singles out only s; for another variable the constant term is positive.
        Assert.Equal(1 - x, Polynomial.Gcd(x.Pow(2) - 1, x.Pow(3) - 1));
    }

    [Fact]
    public void Gcd_SeveralVariables_NotSupportedYet()
    {
        Polynomial g1 = Polynomial.Of(new Symbol("G1"));

        Assert.Throws<NotSupportedException>(() => Polynomial.Gcd(g1 + 1, PS + 1));
    }

    // Properties (200 random cases)

    [Fact]
    public void Gcd_OfMultiples_IsDivisibleByCommonFactor()
    {
        Property.ForAll(20261227, 200, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomNonZeroPolynomial(r)), Size, c =>
        {
            Polynomial gcd = Polynomial.Gcd(c.A * c.C, c.B * c.C);

            Assert.True(Polynomial.TryDivideExact(gcd, c.C, out _), $"gcd {gcd} is not divisible by {c.C}");
        });
    }

    [Fact]
    public void Gcd_OfMultiples_IsCommonFactorTimesGcd()
    {
        Property.ForAll(20261228, 200, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomNonZeroPolynomial(r)), Size, c =>
        {
            // In a unique factorization domain gcd(ac, bc) = c·gcd(a, b), up to the normalization.
            Assert.Equal((c.C * Polynomial.Gcd(c.A, c.B)).PrimitivePart(), Polynomial.Gcd(c.A * c.C, c.B * c.C));
        });
    }

    [Fact]
    public void Gcd_DividesBoth_IsSymmetric_AndPrimitive()
    {
        Property.ForAll(20261229, 200, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), C: RandomNonZeroPolynomial(r)), Size, c =>
        {
            Polynomial a = c.A * c.C;
            Polynomial b = c.B * c.C;
            Polynomial gcd = Polynomial.Gcd(a, b);

            Assert.Equal(gcd, Polynomial.Gcd(b, a));
            Assert.Equal(gcd, gcd.PrimitivePart());
            if (!gcd.IsZero)
            {
                Assert.True(Polynomial.TryDivideExact(a, gcd, out Polynomial? restA), $"{gcd} does not divide {a}");
                Assert.True(Polynomial.TryDivideExact(b, gcd, out Polynomial? restB), $"{gcd} does not divide {b}");

                // What is left has no common factor.
                if (!restA.IsZero && !restB.IsZero)
                {
                    Assert.Equal(Polynomial.One, Polynomial.Gcd(restA, restB));
                }
            }
        });
    }

    // Generators: polynomials in s of degree up to 3 with small integer coefficients.

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromCoefficients(S, [.. Enumerable.Range(0, random.Next(1, 5)).Select(_ => Polynomial.Constant(random.Next(-4, 5)))]);

    private static Polynomial RandomNonZeroPolynomial(Random random)
    {
        Polynomial p = RandomPolynomial(random);
        return p.IsZero ? PS + random.Next(-3, 4) : p;
    }

    private static int Size((Polynomial A, Polynomial B, Polynomial C) c) =>
        c.A.Terms.Count + c.B.Terms.Count + c.C.Terms.Count;
}
