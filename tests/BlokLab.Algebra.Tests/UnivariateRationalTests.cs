using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests;

/// <summary>Values and derivatives of polynomials and rational functions over Q(√d) (LAL-005).</summary>
public class UnivariateRationalTests
{
    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static UnivariatePolynomial P(params long[] coefficients) =>
        UnivariatePolynomial.FromCoefficients(coefficients.Select(c => Q(c)));

    private static QuadraticSurd S(long a, long b, int d) => QuadraticSurd.Create(Q(a), Q(b), d);

    private static QuadraticSurd R(long n, long d = 1) => new(Q(n, d));

    [Fact]
    public void Polynomial_AtARootWithASquareRoot_IsZeroExactly()
    {
        Assert.True(P(1, 2, -1).Evaluate(S(-1, 1, 2)).IsZero);       // s² + 2s − 1 at −1 + √2
        Assert.True(P(1, 2, -1).Evaluate(S(-1, -1, 2)).IsZero);
        Assert.Equal(S(3, 2, 2), P(1, 0, 0).Evaluate(S(1, 1, 2)));    // s² at 1 + √2
        Assert.Equal(S(7, 5, 2), P(1, 0, 0, 0).Evaluate(S(1, 1, 2)));
    }

    [Fact]
    public void Polynomial_AtAComplexPole_IsZeroExactly()
    {
        ExactComplex pole = new(R(-2), R(3));
        Assert.True(P(1, 4, 13).Evaluate(pole).IsZero);
        Assert.True(P(1, 4, 13).Evaluate(pole.Conjugate()).IsZero);
        Assert.False(P(1, 4, 14).Evaluate(pole).IsZero);
        ExactComplex rootTwo = new(R(-1), S(0, 1, 2));
        Assert.True(P(1, 2, 3).Evaluate(rootTwo).IsZero);              // s = −1 + j√2
    }

    [Fact]
    public void RationalFunction_Value()
    {
        var function = new UnivariateRational(P(1, 1), P(1, 0, 4));    // (s + 1)/(s² + 4)

        Assert.Equal(R(2, 5), function.Evaluate(R(1)));
        Assert.Equal(new ExactComplex(R(1, 4), R(0)), function.Evaluate(ExactComplex.Zero));
        Assert.Throws<DivideByZeroException>(() => function.Evaluate(new ExactComplex(R(0), R(2))));    // pole 2j
    }

    [Fact]
    public void QuotientRule_IsShownPartByPart()
    {
        var function = new UnivariateRational(P(1, 1), P(1, 0, 4));
        DerivativeStep step = function.DerivativeStep();

        Assert.Equal(P(1, 1), step.Numerator);
        Assert.Equal(P(1, 0, 4), step.Denominator);
        Assert.Equal(P(1), step.NumeratorDerivative);
        Assert.Equal(P(2, 0), step.DenominatorDerivative);
        Assert.Equal(P(-1, -2, 4), step.ResultNumerator);              // 1·(s² + 4) − (s + 1)·2s = −s² − 2s + 4
        Assert.Equal(P(1, 0, 8, 0, 16), step.ResultDenominator);       // (s² + 4)²
    }

    [Fact]
    public void Derivative_IsReduced()
    {
        var oneOverSSquared = new UnivariateRational(P(1), P(1, 0, 0));

        UnivariateRational first = oneOverSSquared.Derivative();
        Assert.Equal(P(-2), first.Numerator);                          // −2/s³
        Assert.Equal(P(1, 0, 0, 0), first.Denominator);
        Assert.Equal(P(6), oneOverSSquared.Derivative(2).Numerator);   // 6/s⁴
        Assert.Equal(P(1, 0, 0, 0, 0), oneOverSSquared.Derivative(2).Denominator);
        Assert.Same(oneOverSSquared, oneOverSSquared.Derivative(0));
    }

    [Fact]
    public void ResidueAtADoublePole_FromTheSet()
    {
        // F(s) = 2/(s²(3s + 1)); the residue of F(s)e^(st) at s = 0 needs (d/ds)[2e^(st)/(3s + 1)] at 0 = 2t − 6.
        // Here: the derivative of g(s) = 2/(3s + 1) at 0 is −6.
        var g = new UnivariateRational(P(2), P(3, 1));

        Assert.Equal(R(2), g.Evaluate(R(0)));
        Assert.Equal(R(-6), g.Derivative().Evaluate(R(0)));
        Assert.Equal(R(36), g.Derivative(2).Evaluate(R(0)));
    }

    [Fact]
    public void ZeroDenominator_Throws() =>
        Assert.Throws<ArgumentException>(() => new UnivariateRational(P(1), UnivariatePolynomial.Zero));

    [Fact]
    public void Derivative_AgreesWithTheDifferenceQuotient_OnRandomData()
    {
        Property.ForAll(
            seed: 20260106,
            count: 1500,
            random =>
            {
                UnivariatePolynomial Poly(int degree) =>
                    UnivariatePolynomial.FromCoefficients(Enumerable.Range(0, degree + 1).Select(i => i == 0 ? Q(random.Next(1, 5)) : Q(random.Next(-5, 6))));
                return (Poly(random.Next(0, 4)), Poly(random.Next(1, 4)), random.Next(-8, 9) / 4.0 + 0.123);
            },
            t => t.Item1.Degree + t.Item2.Degree,
            t =>
            {
                (UnivariatePolynomial f, UnivariatePolynomial g, double x) = t;
                var function = new UnivariateRational(f, g);
                double Value(double point) => f.Evaluate(new System.Numerics.Complex(point, 0)).Real / g.Evaluate(new System.Numerics.Complex(point, 0)).Real;
                double denominator = g.Evaluate(new System.Numerics.Complex(x, 0)).Real;
                if (Math.Abs(denominator) < 0.5)
                {
                    return;
                }

                double h = 1e-5;
                double numeric = (Value(x + h) - Value(x - h)) / (2 * h);
                QuadraticSurd exactPoint = new(BigRational.Parse(x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
                double exact = function.Derivative().Evaluate(exactPoint).ToDouble();
                Assert.True(Math.Abs(numeric - exact) <= 1e-5 * Math.Max(1, Math.Abs(exact)), $"{numeric} vs {exact}");
            });
    }
}
