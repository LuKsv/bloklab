using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests;

/// <summary>Exact roots of a quadratic trinomial (LAL-003).</summary>
public class QuadraticRootsTests
{
    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static QuadraticSurd S(long a, long b, int d) => QuadraticSurd.Create(Q(a), Q(b), d);

    private static ExactComplex R(QuadraticSurd value) => value;

    private static ExactComplex C(QuadraticSurd re, QuadraticSurd im) => new(re, im);

    [Fact]
    public void ComplexPair_WithRationalParts()
    {
        QuadraticRoots roots = QuadraticRoots.Of(1, 4, 13);          // s² + 4s + 13

        Assert.Equal(QuadraticRootsKind.Complex, roots.Kind);
        Assert.Equal(Q(-36), roots.Discriminant);
        Assert.Equal(new QuadraticSurd(Q(6)), roots.SqrtOfAbsoluteDiscriminant);
        Assert.Equal([C(-2, 3), C(-2, -3)], roots.Roots);
        Assert.Equal(Q(-2), roots.Sigma);
        Assert.Equal(new QuadraticSurd(Q(3)), roots.Omega);
        Assert.Equal("Δ = b² − 4ac = 4² − 4·1·13 = -36", roots.DiscriminantStep);
    }

    [Fact]
    public void DoubleRoot()
    {
        QuadraticRoots roots = QuadraticRoots.Of(1, 4, 4);           // (s + 2)²

        Assert.Equal(QuadraticRootsKind.Double, roots.Kind);
        Assert.Equal([R(-2)], roots.Roots);
        Assert.Equal(QuadraticSurd.Zero, roots.Omega);
    }

    [Fact]
    public void TwoRealRoots_WithSquareRoot()
    {
        QuadraticRoots roots = QuadraticRoots.Of(1, 2, -1);          // s² + 2s − 1 = 0 → −1 ± √2

        Assert.Equal(QuadraticRootsKind.TwoReal, roots.Kind);
        Assert.Equal(Q(8), roots.Discriminant);
        Assert.Equal(S(0, 2, 2), roots.SqrtOfAbsoluteDiscriminant);   // √8 = 2√2
        Assert.Equal([R(S(-1, -1, 2)), R(S(-1, 1, 2))], roots.Roots);
    }

    [Fact]
    public void ComplexPair_WithSquareRootFrequency()
    {
        QuadraticRoots roots = QuadraticRoots.Of(1, 2, 3);           // s² + 2s + 3 → −1 ± j√2

        Assert.Equal(Q(-8), roots.Discriminant);
        Assert.Equal(S(0, 1, 2), roots.Omega);
        Assert.Equal([C(-1, S(0, 1, 2)), C(-1, S(0, -1, 2))], roots.Roots);
    }

    [Fact]
    public void WithoutAbsoluteTerm_RootsAreZeroAndRational()
    {
        QuadraticRoots roots = QuadraticRoots.Of(3, 1, 0);           // 3s² + s = s(3s + 1)

        Assert.Equal(QuadraticRootsKind.TwoReal, roots.Kind);
        Assert.Equal([R(new QuadraticSurd(Q(-1, 3))), R(0)], roots.Roots);
    }

    [Fact]
    public void FractionalCoefficients()
    {
        QuadraticRoots roots = QuadraticRoots.Of(Q(1, 2), Q(3, 2), Q(1));   // s²/2 + 3s/2 + 1 = ½(s + 1)(s + 2)

        Assert.Equal([R(-2), R(-1)], roots.Roots);
        Assert.Equal(Q(1, 4), roots.Discriminant);
    }

    [Fact]
    public void NegativeLeadingCoefficient_StillOrdersTheRoots()
    {
        QuadraticRoots roots = QuadraticRoots.Of(-1, 3, -2);         // −s² + 3s − 2 = −(s − 1)(s − 2)

        Assert.Equal([R(1), R(2)], roots.Roots);
    }

    [Fact]
    public void ComplexPair_WithNegativeLeadingCoefficient_HasPositiveFrequency()
    {
        QuadraticRoots roots = QuadraticRoots.Of(-1, -4, -13);

        Assert.Equal(new QuadraticSurd(Q(3)), roots.Omega);
        Assert.Equal([C(-2, 3), C(-2, -3)], roots.Roots);
    }

    [Fact]
    public void LargeSquareFactor_IsPulledOut()
    {
        QuadraticRoots roots = QuadraticRoots.Of(1, 0, -72);         // s² = 72 → ±6√2

        Assert.Equal([R(S(0, -6, 2)), R(S(0, 6, 2))], roots.Roots);
    }

    [Fact]
    public void FromAPolynomial()
    {
        var polynomial = UnivariatePolynomial.FromCoefficients([Q(1), Q(4), Q(13)]);

        Assert.Equal(QuadraticRoots.Of(1, 4, 13).Roots, QuadraticRoots.Of(polynomial).Roots);
        Assert.Throws<ArgumentException>(() => QuadraticRoots.Of(UnivariatePolynomial.FromCoefficients([Q(1), Q(1)])));
    }

    [Fact]
    public void ZeroLeadingCoefficient_Throws() =>
        Assert.Throws<ArgumentException>(() => QuadraticRoots.Of(0, 1, 1));

    [Fact]
    public void EveryRoot_SatisfiesTheEquationExactly_OnRandomData()
    {
        Property.ForAll(
            seed: 20260104,
            count: 2000,
            random =>
            {
                BigRational Coefficient() => new(random.Next(-12, 13), random.Next(1, 5));
                BigRational a = Coefficient();
                return (a.IsZero ? BigRational.One : a, Coefficient(), Coefficient());
            },
            t => (int)(System.Numerics.BigInteger.Abs(t.Item1.Numerator) + System.Numerics.BigInteger.Abs(t.Item2.Numerator) + System.Numerics.BigInteger.Abs(t.Item3.Numerator)),
            t =>
            {
                (BigRational a, BigRational b, BigRational c) = t;
                QuadraticRoots roots = QuadraticRoots.Of(a, b, c);
                ExactComplex A = a;
                ExactComplex B = b;
                ExactComplex Cc = c;
                Assert.All(roots.Roots, root => Assert.True(((A * root * root) + (B * root) + Cc).IsZero, $"root {root}"));
                Assert.Equal(roots.Kind == QuadraticRootsKind.Double ? 1 : 2, roots.Roots.Length);
            });
    }
}
