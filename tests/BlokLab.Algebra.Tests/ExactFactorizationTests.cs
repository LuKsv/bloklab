using System.Numerics;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests;

/// <summary>Denominators factored as in a textbook (LAL-004).</summary>
public class ExactFactorizationTests
{
    private static BigRational Q(long n, long d = 1) => new(n, d);

    private static UnivariatePolynomial P(params long[] coefficients) =>
        UnivariatePolynomial.FromCoefficients(coefficients.Select(c => Q(c)));

    private static ExactFactorization Of(params long[] coefficients) => ExactFactorization.Of(P(coefficients));

    private static string Text(ExactFactorization factorization) =>
        TextFormatter.Format(factorization.ToMathNode(Symbol.S));

    [Fact]
    public void LeadingCoefficient_IsPulledOut_AsInTheTextbook()
    {
        ExactFactorization factorization = Of(3, 1);              // 3s + 1 = 3(s + 1/3)

        Assert.Equal(Q(3), factorization.Constant);
        ExactFactor factor = Assert.Single(factorization.Factors);
        Assert.Equal(UnivariatePolynomial.FromCoefficients([Q(1), Q(1, 3)]), factor.Polynomial);
        Assert.Equal(ExactFactorKind.RationalRoot, factor.Kind);
        Assert.Equal(new QuadraticSurd(Q(-1, 3)), factor.Roots[0].Real);
        Assert.Equal("3*(s + 1/3)", Text(factorization));
    }

    [Fact]
    public void SetDenominators_WithPolesAndMultiplicities()
    {
        // s²(3s + 1) = 3s³ + s²
        ExactFactorization first = Of(3, 1, 0, 0);
        Assert.Equal(Q(3), first.Constant);
        Assert.Equal([(2, ExactFactorKind.RationalRoot), (1, ExactFactorKind.RationalRoot)], first.Factors.Select(f => (f.Power, f.Kind)).OrderByDescending(f => f.Item1).ToArray());

        // (s + 2)(s − 3)² = s³ − 4s² − 3s + 18
        ExactFactorization second = Of(1, -4, -3, 18);
        Assert.Equal([Q(3), Q(-2)], second.Factors.Select(f => -f.Polynomial.Coefficients[1]).ToArray());
        Assert.Equal([2, 1], second.Factors.Select(f => f.Power).ToArray());

        // (s + 1)²
        Assert.Equal((2, Q(-1)), Single(Of(1, 2, 1)));

        // s² + 4s + 13: a complex pair −2 ± 3j
        ExactFactor pair = Assert.Single(Of(1, 4, 13).Factors);
        Assert.Equal(ExactFactorKind.ComplexPair, pair.Kind);
        Assert.Equal(2, pair.Roots.Length);
        Assert.Equal(new ExactComplex(new QuadraticSurd(Q(-2)), new QuadraticSurd(Q(3))), pair.Roots[0]);
    }

    private static (int Power, BigRational Root) Single(ExactFactorization factorization)
    {
        ExactFactor factor = Assert.Single(factorization.Factors);
        return (factor.Power, -factor.Polynomial.Coefficients[1]);
    }

    [Fact]
    public void QuadraticWithIrrationalRealRoots_HasExactRoots()
    {
        ExactFactor factor = Assert.Single(Of(1, 2, -1).Factors);   // s² + 2s − 1

        Assert.Equal(ExactFactorKind.IrrationalRealRoots, factor.Kind);
        Assert.Equal(
            [new ExactComplex(QuadraticSurd.Create(Q(-1), Q(-1), 2), QuadraticSurd.Zero), new ExactComplex(QuadraticSurd.Create(Q(-1), Q(1), 2), QuadraticSurd.Zero)],
            factor.Roots);
    }

    [Fact]
    public void ComplexPair_WithSquareRootFrequency()
    {
        ExactFactor factor = Assert.Single(Of(1, 2, 3).Factors);

        Assert.Equal(ExactFactorKind.ComplexPair, factor.Kind);
        Assert.Equal(QuadraticSurd.Create(Q(0), Q(1), 2), factor.Roots[0].Imaginary);
    }

    [Fact]
    public void Quartic_SplitsIntoTwoRationalQuadratics()
    {
        ExactFactorization factorization = Of(1, 0, 0, 0, 4);       // s⁴ + 4

        Assert.True(factorization.IsExact);
        Assert.Equal(
            [P(1, -2, 2), P(1, 2, 2)],
            factorization.Factors.Select(f => f.Polynomial).OrderBy(p => p.Coefficients[1]).ToArray());
        Assert.All(factorization.Factors, f => Assert.Equal(ExactFactorKind.ComplexPair, f.Kind));
        Assert.Equal(P(1, 0, 0, 0, 4), factorization.Expand());
    }

    [Fact]
    public void Quartic_WithNonMonicRationalSplit()
    {
        // (2s² + s + 3)(s² + 2s + 5) = 2s⁴ + 5s³ + 15s² + 11s + 15 has no rational roots
        UnivariatePolynomial polynomial = P(2, 1, 3) * P(1, 2, 5);
        ExactFactorization factorization = ExactFactorization.Of(polynomial);

        Assert.True(factorization.IsExact);
        Assert.Equal(2, factorization.Factors.Length);
        Assert.Equal(Q(2), factorization.Constant);
        Assert.Equal(polynomial, factorization.Expand());
    }

    [Fact]
    public void Quartic_ThatDoesNotSplit_IsApproximate_WithAFlag()
    {
        ExactFactorization factorization = Of(1, 0, 0, 0, -2);      // s⁴ − 2 is irreducible over Q

        Assert.False(factorization.IsExact);
        ExactFactor factor = Assert.Single(factorization.Factors);
        Assert.Equal(ExactFactorKind.Approximate, factor.Kind);
        Assert.Equal(4, factor.ApproximateRoots.Length);
        Assert.All(factor.ApproximateRoots, root => Assert.True(Complex.Abs(Complex.Pow(root, 4) - 2) < 1e-9));
    }

    [Fact]
    public void Cubic_WithoutRationalRoots_IsApproximate()
    {
        ExactFactorization factorization = Of(1, 0, 1, 1);          // s³ + s + 1

        Assert.False(factorization.IsExact);
        Assert.Equal(3, Assert.Single(factorization.Factors).ApproximateRoots.Length);
    }

    [Fact]
    public void MixedFactors_AreOrderedByKind()
    {
        // (s + 1)(s² + 4s + 13)(s² + 2s − 1)
        UnivariatePolynomial polynomial = P(1, 1) * P(1, 4, 13) * P(1, 2, -1);
        ExactFactorization factorization = ExactFactorization.Of(polynomial);

        Assert.Equal(
            [ExactFactorKind.RationalRoot, ExactFactorKind.IrrationalRealRoots, ExactFactorKind.ComplexPair],
            factorization.Factors.Select(f => f.Kind).ToArray());
        Assert.Equal(polynomial, factorization.Expand());
    }

    [Fact]
    public void NegativeConstant_GivesAMinusBeforeTheProduct()
    {
        Assert.Equal("-2*(s + 1)", Text(Of(-2, -2)));
    }

    [Fact]
    public void Zero_Throws() =>
        Assert.Throws<ArgumentException>(() => ExactFactorization.Of(UnivariatePolynomial.Zero));

    [Fact]
    public void ExpandingTheFactorization_GivesTheOriginal_OnRandomData()
    {
        Property.ForAll(
            seed: 20260105,
            count: 1500,
            random =>
            {
                int degree = random.Next(1, 6);
                return UnivariatePolynomial.FromCoefficients(
                    Enumerable.Range(0, degree + 1).Select(i => i == 0 ? Q(random.Next(1, 5), random.Next(1, 3)) : Q(random.Next(-6, 7), random.Next(1, 3))));
            },
            polynomial => polynomial.Degree,
            polynomial =>
            {
                ExactFactorization factorization = ExactFactorization.Of(polynomial);
                Assert.Equal(polynomial, factorization.Expand());
                foreach (ExactFactor factor in factorization.Factors.Where(f => f.IsExact))
                {
                    foreach (ExactComplex root in factor.Roots)
                    {
                        ExactComplex value = ExactComplex.Zero;
                        foreach (BigRational coefficient in factor.Polynomial.Coefficients)
                        {
                            value = (value * root) + coefficient;
                        }

                        Assert.True(value.IsZero, $"{root} is not a root of {factor.Polynomial}");
                    }
                }
            });
    }

    private static UnivariatePolynomial Product(params UnivariatePolynomial[] factors) =>
        factors.Aggregate(P(1), (product, factor) => product * factor);

    [Fact]
    public void ThreeQuadraticFactors_AreFoundExactly()
    {
        // (s² + 1)(s² + 2s + 5)(s² − 2s + 10)
        UnivariatePolynomial polynomial = Product(P(1, 0, 1), P(1, 2, 5), P(1, -2, 10));

        ExactFactorization factorization = ExactFactorization.Of(polynomial);

        Assert.True(factorization.IsExact);
        Assert.All(factorization.Factors, factor => Assert.Equal(ExactFactorKind.ComplexPair, factor.Kind));
        Assert.Equal(
            [P(1, -2, 10), P(1, 0, 1), P(1, 2, 5)],
            factorization.Factors.Select(factor => factor.Polynomial).OrderBy(factor => factor.Coefficients[1]).ToArray());
        Assert.Equal(polynomial, factorization.Expand());
    }

    [Fact]
    public void QuadraticFactorsWithFractions_AndAnIrreducibleCubic_AreSplitOff()
    {
        // (2s² + s + 3)(s² + 3)(s³ + s + 1): the cubic has no rational roots and stays approximate.
        UnivariatePolynomial polynomial = Product(P(2, 1, 3), P(1, 0, 3), P(1, 0, 1, 1));

        ExactFactorization factorization = ExactFactorization.Of(polynomial);

        Assert.Equal(polynomial, factorization.Expand());
        Assert.Contains(factorization.Factors, factor => factor.Polynomial == UnivariatePolynomial.FromCoefficients([Q(1), Q(1, 2), Q(3, 2)]));
        Assert.Contains(factorization.Factors, factor => factor.Polynomial == P(1, 0, 3));
        Assert.Single(factorization.Factors, factor => factor.Kind == ExactFactorKind.Approximate && factor.Polynomial.Degree == 3);
    }

    [Fact]
    public void AnIrreducibleSextic_StaysWhole()
    {
        // s⁶ + s + 1 has no quadratic factor over the rationals.
        ExactFactorization factorization = Of(1, 0, 0, 0, 0, 1, 1);

        ExactFactor factor = Assert.Single(factorization.Factors);
        Assert.Equal(6, factor.Polynomial.Degree);
        Assert.Equal(ExactFactorKind.Approximate, factor.Kind);
    }
}
