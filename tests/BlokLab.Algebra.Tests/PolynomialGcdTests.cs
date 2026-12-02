namespace BlokLab.Algebra.Tests;

public class PolynomialGcdTests
{
    private static readonly Symbol S = Symbol.S;
    private static readonly Polynomial PS = Polynomial.Of(S);
    private static readonly Polynomial PG1 = Polynomial.Of(new Symbol("G1"));
    private static readonly Polynomial PG2 = Polynomial.Of(new Symbol("G2"));
    private static readonly Polynomial PG3 = Polynomial.Of(new Symbol("G3"));
    private static readonly Polynomial PH1 = Polynomial.Of(new Symbol("H1"));
    private static readonly Polynomial PH2 = Polynomial.Of(new Symbol("H2"));
    private static readonly Polynomial PK = Polynomial.Of(new Symbol("K"));
    private static readonly Polynomial PT = Polynomial.Of(new Symbol("T"));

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

    // The coprimality proof by evaluation (ALG-028)

    [Fact]
    public void Gcd_CommonFactorWithConstantImagesAtFirstPoints_IsFound()
    {
        // g = (G1 − 2)(H1 − 3) + 1 is the constant 1 at H1 = 3 and at G1 = 2, the first values the proof tries,
        // so the images there look coprime; only the leading-coefficient check keeps the proof from claiming gcd = 1.
        Polynomial g = ((PG1 - 2) * (PH1 - 3)) + 1;

        Polynomial gcd = Polynomial.Gcd(g * (PG1 + PH1), g * (PG1 - PH1 + 1));

        Assert.Equal(g.PrimitivePart(), gcd);
    }

    [Fact]
    public void Gcd_CoprimeInThreeVariables_IsOne()
    {
        Polynomial a = (2 * PG1) - (48 * PH1.Pow(2) * PS) + (6 * PS.Pow(3));
        Polynomial b = (PG1 * PH1) + (PS.Pow(2) * PG1) - 5;

        Assert.Equal(Polynomial.One, Polynomial.Gcd(a * b + 1, a * (PS + PH1)));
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

    // Several variables (ALG-013): examples from the plan

    [Fact]
    public void Gcd_SeveralVariables_CommonSymbol()
    {
        Assert.Equal(PG1, Polynomial.Gcd((PG1 * PG2) + (PG1 * PH1), PG1 * PG3));
    }

    [Fact]
    public void Gcd_SeveralVariables_CommonLoopFactor()
    {
        Polynomial loop = 1 + (PG1 * PH1);

        Assert.Equal(loop, Polynomial.Gcd(loop * (PG2 + PH2), loop * PG3));
    }

    // Several variables: more examples

    [Fact]
    public void Gcd_SeveralVariables_CommonFactorWithS()
    {
        // (K s + 1)(s + G1) and (K s + 1)(T s - 1): the common factor depends on K and s.
        Polynomial common = (PK * PS) + 1;

        Assert.Equal(common, Polynomial.Gcd(common * (PS + PG1), common * ((PT * PS) - 1)));
    }

    [Fact]
    public void Gcd_SeveralVariables_ContentAndPrimitivePartBothCommon()
    {
        // G1(s + 1)^2 (s + G2) and G1 H1 (s + 1)(s - G2): common content G1 and common primitive part s + 1.
        Polynomial a = PG1 * (PS + 1).Pow(2) * (PS + PG2);
        Polynomial b = PG1 * PH1 * (PS + 1) * (PS - PG2);

        Assert.Equal(PG1 * (PS + 1), Polynomial.Gcd(a, b));
    }

    [Fact]
    public void Gcd_SeveralVariables_Coprime_IsOne()
    {
        Assert.Equal(Polynomial.One, Polynomial.Gcd(PG1 + PH1, PG1 - PH1));
        Assert.Equal(Polynomial.One, Polynomial.Gcd(1 + (PG1 * PH1), PG2 + PH2));
        Assert.Equal(Polynomial.One, Polynomial.Gcd(PG1, PH1));
    }

    [Fact]
    public void Gcd_SeveralVariables_MonomialsAndPowers()
    {
        Assert.Equal(PG1 * PH1.Pow(2), Polynomial.Gcd(3 * PG1.Pow(2) * PH1.Pow(2), R(1, 2) * PG1 * PH1.Pow(3) * PS));
        Assert.Equal(PG1, Polynomial.Gcd(PG1, (PG1 * PH1) + (PG1 * PS)));
        Assert.Equal((PG1 + PH1).Pow(2), Polynomial.Gcd((PG1 + PH1).Pow(3), (PG1 + PH1).Pow(2) * (PG1 - PH1)));
    }

    [Fact]
    public void Gcd_SeveralVariables_NegatedFactor_NormalizedSign()
    {
        // G1H1 - 1 and 1 - G1H1 give the same gcd, with a positive constant term (docs/MATH.md §7).
        Polynomial loop = 1 - (PG1 * PH1);

        Assert.Equal(loop, Polynomial.Gcd(-loop * PG2, loop * (PH2 + 1)));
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

    [Fact]
    public void Gcd_SeveralVariables_OfMultiples_IsCommonFactorTimesGcd()
    {
        Property.ForAll(20261230, 200, r => (A: RandomMultivariate(r), B: RandomMultivariate(r), C: RandomNonZeroMultivariate(r)), Size, c =>
        {
            Assert.Equal((c.C * Polynomial.Gcd(c.A, c.B)).PrimitivePart(), Polynomial.Gcd(c.A * c.C, c.B * c.C));
        });
    }

    [Fact]
    public void Gcd_SeveralVariables_DividesBoth_IsSymmetric_AndPrimitive()
    {
        Property.ForAll(20261231, 200, r => (A: RandomMultivariate(r), B: RandomMultivariate(r), C: RandomNonZeroMultivariate(r)), Size, c =>
        {
            Polynomial a = c.A * c.C;
            Polynomial b = c.B * c.C;
            Polynomial gcd = Polynomial.Gcd(a, b);

            Assert.Equal(gcd, Polynomial.Gcd(b, a));
            Assert.Equal(gcd, gcd.PrimitivePart());
            Assert.True(Polynomial.TryDivideExact(gcd, c.C, out _), $"gcd {gcd} is not divisible by {c.C}");
            if (!gcd.IsZero)
            {
                Assert.True(Polynomial.TryDivideExact(a, gcd, out Polynomial? restA), $"{gcd} does not divide {a}");
                Assert.True(Polynomial.TryDivideExact(b, gcd, out Polynomial? restB), $"{gcd} does not divide {b}");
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

    // Generators: polynomials in 2-4 of the symbols G1, G2, H1, s, each of degree at most 2.

    private static readonly Symbol[] Pool = [new("G1"), new("G2"), new("H1"), S];

    private static Polynomial RandomMultivariate(Random random)
    {
        Symbol[] symbols = [.. Pool.OrderBy(_ => random.Next()).Take(random.Next(2, 5))];
        return Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 4)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (symbols[random.Next(symbols.Length)], 1))),
             new BigRational(random.Next(-3, 4)))));
    }

    private static Polynomial RandomNonZeroMultivariate(Random random)
    {
        Polynomial p = RandomMultivariate(random);
        return p.IsZero ? Polynomial.Of(Pool[random.Next(Pool.Length)]) + 1 : p;
    }
}
