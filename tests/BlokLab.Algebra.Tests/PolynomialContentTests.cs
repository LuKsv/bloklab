using System.Numerics;

namespace BlokLab.Algebra.Tests;

public class PolynomialContentTests
{
    private static readonly Symbol X = new("x");
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol K = new("K");

    private static readonly Polynomial PX = Polynomial.Of(X);
    private static readonly Polynomial PG1 = Polynomial.Of(G1);
    private static readonly Polynomial PH1 = Polynomial.Of(H1);
    private static readonly Polynomial PK = Polynomial.Of(K);
    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    // Examples from the plan

    [Fact]
    public void NumericContent_And_PrimitivePart_RationalCoefficients()
    {
        Polynomial p = (R(2, 3) * PX) + R(4, 3);

        Assert.Equal(R(2, 3), p.NumericContent);
        Assert.Equal(PX + 2, p.PrimitivePart());
    }

    [Fact]
    public void MonomialContent_CommonSymbols()
    {
        Polynomial p = (PG1.Pow(2) * PH1) + (PG1 * PH1.Pow(2));

        Assert.Equal(Monomial.FromFactors([(G1, 1), (H1, 1)]), p.MonomialContent);
    }

    // Content

    [Fact]
    public void NumericContent_IntegerAndMixedCoefficients()
    {
        Assert.Equal(R(3), ((6 * PX) + 9).NumericContent);
        Assert.Equal(R(1, 6), ((R(1, 2) * PX) + R(1, 3)).NumericContent);
        Assert.Equal(R(3), ((-6 * PX) - 9).NumericContent);
        Assert.Equal(R(5, 2), Polynomial.Constant(R(-5, 2)).NumericContent);
        Assert.Equal(BigRational.Zero, Polynomial.Zero.NumericContent);
    }

    [Fact]
    public void MonomialContent_NoCommonSymbolOrConstantTerm_IsOne()
    {
        Assert.Equal(Monomial.One, (PG1 + PH1).MonomialContent);
        Assert.Equal(Monomial.One, (PG1 + 1).MonomialContent);
        Assert.Equal(Monomial.One, Polynomial.Zero.MonomialContent);
        Assert.Equal(Monomial.Of(G1, 3), (5 * PG1.Pow(3)).MonomialContent);
    }

    [Fact]
    public void NumericContent_HugeCoefficients()
    {
        BigInteger big = BigInteger.Pow(10, 40);

        Polynomial p = (new BigRational(6 * big, 7) * PX) + new BigRational(9 * big, 14);

        Assert.Equal(new BigRational(3 * big, 14), p.NumericContent);
        Assert.Equal((4 * PX) + 3, p.PrimitivePart());
    }

    // Sign rule (docs/MATH.md §7)

    [Fact]
    public void PrimitivePart_PositiveConstantTerm_KeepsSign()
    {
        // 1 - G1H1 stays (the constant term is positive), as in G1/(1 - G1H1).
        Polynomial p = 1 - (PG1 * PH1);

        Assert.Equal(p, p.PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_NegativeConstantTerm_FlipsSign()
    {
        Assert.Equal(1 - (PG1 * PH1), ((PG1 * PH1) - 1).PrimitivePart());
        Assert.Equal(2 - (3 * PG1), ((6 * PG1) - 4).PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_NoConstantTerm_FirstTermPositive()
    {
        // Terms in order: G1 (degree 1) before G1*H1 (degree 2).
        Assert.Equal(PG1 - (PG1 * PH1), ((PG1 * PH1) - PG1).PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_DependsOnS_HighestPowerOfSPositive()
    {
        Assert.Equal(PS.Pow(2) - 2, (4 - (2 * PS.Pow(2))).PrimitivePart());
        Assert.Equal((3 * PS.Pow(2)) + (2 * PS) - 1, ((R(-3, 2) * PS.Pow(2)) - PS + R(1, 2)).PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_SymbolicLeadingCoefficientInS_NormalizedRecursively()
    {
        // (-K)s^2 + s: the coefficient of s^2 is -K, normalized to K.
        Assert.Equal((PK * PS.Pow(2)) - PS, (PS - (PK * PS.Pow(2))).PrimitivePart());

        // (1 - K)s + 1: the coefficient of s is 1 - K, whose constant term is positive, so it stays.
        Polynomial p = ((1 - PK) * PS) + 1;
        Assert.Equal(p, p.PrimitivePart());

        // (K - 1)s - 1 flips to (1 - K)s + 1.
        Assert.Equal(p, (((PK - 1) * PS) - 1).PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_Constants_AreOne()
    {
        Assert.Equal(Polynomial.One, Polynomial.Constant(R(-7, 3)).PrimitivePart());
        Assert.Equal(Polynomial.One, Polynomial.Constant(5).PrimitivePart());
        Assert.Equal(Polynomial.Zero, Polynomial.Zero.PrimitivePart());
    }

    [Fact]
    public void PrimitivePart_Factor_RebuildsPolynomial()
    {
        Polynomial p = (R(-2, 3) * PX) - R(4, 3);

        Polynomial pp = p.PrimitivePart(out BigRational factor);

        Assert.Equal(PX + 2, pp);
        Assert.Equal(R(-2, 3), factor);
        Assert.Equal(p, factor * pp);
    }

    [Fact]
    public void PrimitivePart_Zero_FactorIsZero()
    {
        Assert.Equal(Polynomial.Zero, Polynomial.Zero.PrimitivePart(out BigRational factor));
        Assert.Equal(BigRational.Zero, factor);
    }

    // Properties

    [Fact]
    public void PrimitivePart_HasCoprimeIntegerCoefficients_AndRebuilds()
    {
        Property.ForAll(20261224, 300, RandomPolynomial, p => p.Terms.Count, p =>
        {
            Polynomial pp = p.PrimitivePart(out BigRational factor);

            Assert.Equal(p, factor * pp);
            if (p.IsZero)
            {
                return;
            }

            Assert.All(pp.Terms, t => Assert.True(t.Coefficient.IsInteger, $"{pp} has a non-integer coefficient"));
            Assert.Equal(BigRational.One, pp.NumericContent);
            Assert.Equal(pp, pp.PrimitivePart());
            Assert.Equal(p.NumericContent, factor.Abs());
        });
    }

    [Fact]
    public void PrimitivePart_IgnoresConstantFactors()
    {
        Property.ForAll(20261225, 300, r => (P: RandomPolynomial(r), C: new BigRational(r.Next(1, 20) * (r.Next(2) == 0 ? 1 : -1), r.Next(1, 20))), c => c.P.Terms.Count, c =>
        {
            Assert.Equal(c.P.PrimitivePart(), (c.C * c.P).PrimitivePart());
        });
    }

    [Fact]
    public void MonomialContent_DividesEveryTerm_AndQuotientHasNone()
    {
        Property.ForAll(20261226, 300, RandomPolynomial, p => p.Terms.Count, p =>
        {
            Monomial content = p.MonomialContent;

            Assert.True(Polynomial.TryDivideExact(p, Polynomial.FromTerms([(content, BigRational.One)]), out Polynomial? rest));
            Assert.Equal(Monomial.One, rest.MonomialContent);
        });
    }

    // Generators

    private static readonly Symbol[] Pool = [G1, H1, K, Symbol.S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 3)))),
             new BigRational(random.Next(-12, 13), random.Next(1, 7)))));
}
