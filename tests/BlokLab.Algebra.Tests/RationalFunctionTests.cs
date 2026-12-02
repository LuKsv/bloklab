namespace BlokLab.Algebra.Tests;

public class RationalFunctionTests
{
    private static readonly Polynomial PS = Polynomial.Of(Symbol.S);
    private static readonly Polynomial PG1 = Polynomial.Of(new Symbol("G1"));
    private static readonly Polynomial PG2 = Polynomial.Of(new Symbol("G2"));
    private static readonly Polynomial PH1 = Polynomial.Of(new Symbol("H1"));
    private static readonly Polynomial PK = Polynomial.Of(new Symbol("K"));

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    private static RationalFunction F(Polynomial numerator, Polynomial denominator) => new(numerator, denominator);

    // Examples from the plan

    [Fact]
    public void Normalize_CommonSymbolAndNumber_Cancel()
    {
        RationalFunction f = F(2 * PG1, 4 * PG1 * PH1);

        Assert.Equal(Polynomial.One, f.Numerator);
        Assert.Equal(2 * PH1, f.Denominator);
    }

    [Fact]
    public void Normalize_CommonPolynomialFactor_Cancels()
    {
        RationalFunction f = F(PS.Pow(2) - 1, PS - 1);

        Assert.Equal(PS + 1, f.Numerator);
        Assert.Equal(Polynomial.One, f.Denominator);
    }

    [Fact]
    public void Normalize_NegativeDenominator_MovesSignUp()
    {
        RationalFunction f = F(Polynomial.Constant(-1), -PS);

        Assert.Equal(Polynomial.One, f.Numerator);
        Assert.Equal(PS, f.Denominator);
    }

    [Fact]
    public void Normalize_PositiveFeedbackLoop_StaysAsWritten()
    {
        // G1/(1 - G1H1): the constant term of the denominator is positive, so it stays.
        RationalFunction f = F(PG1, 1 - (PG1 * PH1));

        Assert.Equal(PG1, f.Numerator);
        Assert.Equal(1 - (PG1 * PH1), f.Denominator);

        // -G1/(G1H1 - 1) is the same function and gets the same form.
        Assert.Equal(f, F(-PG1, (PG1 * PH1) - 1));
    }

    [Fact]
    public void Equality_AfterNormalization()
    {
        Assert.Equal(F(PG1, 1 + (PG1 * PH1)), F(PG1 * (PS + 2), (1 + (PG1 * PH1)) * (PS + 2)));
        Assert.Equal(F(PS + 1, PS + 2), F((3 * PS) + 3, (3 * PS) + 6));
        Assert.NotEqual(F(PS + 1, PS + 2), F(PS + 2, PS + 1));
        Assert.Equal(F(PS, PS + 1).GetHashCode(), F(2 * PS, (2 * PS) + 2).GetHashCode());
    }

    // More normalization cases

    [Fact]
    public void Normalize_RationalCoefficients_BecomeIntegers()
    {
        // (s/2) / (s/3 + 1) = 3s / (2s + 6)
        RationalFunction f = F(R(1, 2) * PS, (R(1, 3) * PS) + 1);

        Assert.Equal(3 * PS, f.Numerator);
        Assert.Equal((2 * PS) + 6, f.Denominator);
    }

    [Fact]
    public void Normalize_JointContentOnly_NotDenominatorContent()
    {
        // 1/(2s + 2): the coefficients 1, 2, 2 have no common divisor, so nothing changes.
        RationalFunction f = F(Polynomial.One, (2 * PS) + 2);
        Assert.Equal(Polynomial.One, f.Numerator);
        Assert.Equal((2 * PS) + 2, f.Denominator);

        // 3/(6s + 3) = 1/(2s + 1).
        RationalFunction g = F(Polynomial.Constant(3), (6 * PS) + 3);
        Assert.Equal(Polynomial.One, g.Numerator);
        Assert.Equal((2 * PS) + 1, g.Denominator);
    }

    [Fact]
    public void Normalize_DenominatorWithS_LeadingCoefficientPositive()
    {
        // K/(2 - T s) style: the highest power of s gets a positive coefficient.
        RationalFunction f = F(PK, 2 - (3 * PS));

        Assert.Equal(-PK, f.Numerator);
        Assert.Equal((3 * PS) - 2, f.Denominator);
    }

    [Fact]
    public void Normalize_ConstantDenominator_DividesNumerator()
    {
        RationalFunction f = F((2 * PG1) + 4, Polynomial.Constant(-6));

        Assert.Equal(-PG1 - 2, f.Numerator);
        Assert.Equal(Polynomial.Constant(3), f.Denominator);
    }

    [Fact]
    public void Normalize_EqualNumeratorAndDenominator_IsOne()
    {
        Polynomial p = (PG1 * PS) + PG2;

        Assert.Equal(RationalFunction.One, F(p, p));
        Assert.Equal(RationalFunction.One, F(-2 * p, -2 * p));
        Assert.Equal(F(Polynomial.Constant(-1), Polynomial.One), F(p, -p));
    }

    [Fact]
    public void Zero_HasDenominatorOne()
    {
        RationalFunction f = F(Polynomial.Zero, (5 * PS) + PG1);

        Assert.True(f.IsZero);
        Assert.Equal(RationalFunction.Zero, f);
        Assert.Equal(Polynomial.One, f.Denominator);
        Assert.False(RationalFunction.One.IsZero);
    }

    [Fact]
    public void ZeroDenominator_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => F(PS, Polynomial.Zero));
        Assert.Throws<DivideByZeroException>(() => F(Polynomial.Zero, Polynomial.Zero));
    }

    [Fact]
    public void Factories()
    {
        Assert.Equal(PG1, RationalFunction.Of(new Symbol("G1")).Numerator);
        Assert.Equal(Polynomial.One, RationalFunction.Of(new Symbol("G1")).Denominator);
        Assert.Equal(F(PS + 1, Polynomial.One), RationalFunction.FromPolynomial(PS + 1));

        // A rational constant is an integer over an integer.
        RationalFunction half = RationalFunction.Constant(R(-1, 2));
        Assert.Equal(Polynomial.Constant(-1), half.Numerator);
        Assert.Equal(Polynomial.Constant(2), half.Denominator);

        // A polynomial with fractions keeps integer coefficients: (s + 1)/2.
        RationalFunction p = RationalFunction.FromPolynomial((R(1, 2) * PS) + R(1, 2));
        Assert.Equal(PS + 1, p.Numerator);
        Assert.Equal(Polynomial.Constant(2), p.Denominator);
    }

    [Fact]
    public void ToString_PlainText()
    {
        Assert.Equal("G1/(1 - G1*H1)", F(PG1, 1 - (PG1 * PH1)).ToString());
        Assert.Equal("1/(2*H1)", F(2 * PG1, 4 * PG1 * PH1).ToString());
        Assert.Equal("1 + s", F(PS.Pow(2) - 1, PS - 1).ToString()); // internal term order; display order is ALG-021
        Assert.Equal("0", RationalFunction.Zero.ToString());
    }

    // Properties

    [Fact]
    public void Normalize_IsCanonical_AndKeepsTheFunction()
    {
        Property.ForAll(20261233, 200, r => (N: RandomPolynomial(r), D: RandomNonZeroPolynomial(r), C: RandomNonZeroPolynomial(r), K: RandomScale(r)), Size, c =>
        {
            RationalFunction f = F(c.N, c.D);

            // The same function: N·D' = N'·D.
            Assert.Equal(c.N * f.Denominator, f.Numerator * c.D);

            // Canonical: the same result for a scaled and extended representation.
            Assert.Equal(f, F(c.K * c.N * c.C, c.K * c.D * c.C));

            // Reduced, integer coefficients without a common divisor, normal sign of the denominator.
            Assert.Equal(Polynomial.One, Polynomial.Gcd(f.Numerator, f.Denominator));
            Assert.All(f.Numerator.Terms.Concat(f.Denominator.Terms), t => Assert.True(t.Coefficient.IsInteger, $"{f} has a non-integer coefficient"));
            Assert.Equal(f.Denominator, f.Denominator.PrimitivePart() * f.Denominator.NumericContent);
            Assert.Equal(BigRational.One, Gcd(f.Numerator.NumericContent, f.Denominator.NumericContent));
        });
    }

    // Generators: polynomials in G1, H1, s of small degree.

    private static readonly Symbol[] Pool = [new("G1"), new("H1"), Symbol.S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 4)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], 1))),
             new BigRational(random.Next(-4, 5), random.Next(1, 4)))));

    private static Polynomial RandomNonZeroPolynomial(Random random)
    {
        Polynomial p = RandomPolynomial(random);
        return p.IsZero ? Polynomial.Of(Pool[random.Next(Pool.Length)]) - 2 : p;
    }

    private static BigRational RandomScale(Random random) => new(random.Next(1, 7) * (random.Next(2) == 0 ? 1 : -1), random.Next(1, 7));

    private static int Size((Polynomial N, Polynomial D, Polynomial C, BigRational K) c) =>
        c.N.Terms.Count + c.D.Terms.Count + c.C.Terms.Count;

    private static BigRational Gcd(BigRational a, BigRational b) =>
        a.IsZero ? b : new BigRational(System.Numerics.BigInteger.GreatestCommonDivisor(a.Numerator, b.Numerator), a.Denominator * b.Denominator / System.Numerics.BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator));
}
