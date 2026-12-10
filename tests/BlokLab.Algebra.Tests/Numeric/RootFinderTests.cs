using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests.Numeric;

public class RootFinderTests
{
    private static UnivariatePolynomial P(params BigRational[] coefficients) => UnivariatePolynomial.FromCoefficients(coefficients);

    private static UnivariatePolynomial Times(UnivariatePolynomial a, UnivariatePolynomial b)
    {
        BigRational[] result = new BigRational[a.Degree + b.Degree + 1];
        for (int i = 0; i < a.Coefficients.Length; i++)
        {
            for (int j = 0; j < b.Coefficients.Length; j++)
            {
                result[i + j] += a.Coefficients[i] * b.Coefficients[j];
            }
        }

        return UnivariatePolynomial.FromCoefficients(result);
    }

    private static void AssertRoot(PolynomialRoot root, double real, double imaginary, int multiplicity)
    {
        Assert.True(Complex.Abs(root.Value - new Complex(real, imaginary)) < 1e-9, $"{root.Value} != {real}+{imaginary}j");
        Assert.Equal(multiplicity, root.Multiplicity);
    }

    [Fact]
    public void ComplexPair_QuadraticWithComplexPair_GivesMinus1PlusMinus2j()
    {
        ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(P(1, 2, 5));

        Assert.Equal(2, roots.Length);
        AssertRoot(roots[0], -1, -2, 1);
        AssertRoot(roots[1], -1, 2, 1);
        Assert.Equal(roots[0].Value, Complex.Conjugate(roots[1].Value));
    }

    [Fact]
    public void TripleRoot_OfCubedLinearFactor_IsOneRootWithMultiplicityThree()
    {
        ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(P(1, 3, 3, 1));

        PolynomialRoot only = Assert.Single(roots);
        AssertRoot(only, -1, 0, 3);
        Assert.Equal(new BigRational(-1), only.Exact);
    }

    [Fact]
    public void QuarticXToTheFourthMinusOne_HasFourRootsSortedByRealThenImaginaryPart()
    {
        ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(P(1, 0, 0, 0, -1));

        Assert.Equal(4, roots.Length);
        AssertRoot(roots[0], -1, 0, 1);
        AssertRoot(roots[1], 0, -1, 1);
        AssertRoot(roots[2], 0, 1, 1);
        AssertRoot(roots[3], 1, 0, 1);
    }

    [Fact]
    public void ZeroRootAndRationalRoots_AreFoundExactly()
    {
        // s (2s - 1)(s + 3) = 2s^3 + 5s^2 - 3s
        ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(P(2, 5, -3, 0));

        Assert.Equal([new BigRational(-3), BigRational.Zero, new BigRational(1, 2)], roots.Select(r => r.Exact!.Value));
    }

    [Fact]
    public void IrrationalRoots_OfAQuadraticAndACubic()
    {
        ImmutableArray<PolynomialRoot> quadratic = RootFinder.Roots(P(1, 0, -2));
        AssertRoot(quadratic[0], -Math.Sqrt(2), 0, 1);
        AssertRoot(quadratic[1], Math.Sqrt(2), 0, 1);
        Assert.All(quadratic, root => Assert.Null(root.Exact));

        // s^3 - 2: the real cube root of 2 and a conjugate pair around it.
        ImmutableArray<PolynomialRoot> cubic = RootFinder.Roots(P(1, 0, 0, -2));
        double c = Math.Cbrt(2);
        Assert.Equal(3, cubic.Length);
        AssertRoot(cubic[0], -c / 2, -c * Math.Sqrt(3) / 2, 1);
        AssertRoot(cubic[1], -c / 2, c * Math.Sqrt(3) / 2, 1);
        AssertRoot(cubic[2], c, 0, 1);
    }

    [Fact]
    public void RepeatedComplexPair_KeepsItsMultiplicity()
    {
        // (s^2 + 1)^2
        ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(Times(P(1, 0, 1), P(1, 0, 1)));

        Assert.Equal(2, roots.Length);
        AssertRoot(roots[0], 0, -1, 2);
        AssertRoot(roots[1], 0, 1, 2);
    }

    [Fact]
    public void ConstantHasNoRoots_ZeroPolynomialIsAnError()
    {
        Assert.Empty(RootFinder.Roots(P(7)));
        Assert.Throws<ArgumentException>(() => RootFinder.Roots(UnivariatePolynomial.Zero));
    }

    [Fact]
    public void RandomPolynomialsUpToDegreeEight_RecoverTheirKnownRoots()
    {
        const int Seed = 31031;
        Random random = new(Seed);
        for (int trial = 0; trial < 200; trial++)
        {
            UnivariatePolynomial polynomial = P(random.Next(1, 4));
            List<(double Real, double Imaginary, int Count)> expected = [];
            int degree = 0;
            while (degree < 7)
            {
                bool pair = random.Next(2) == 0 && degree <= 6;
                int multiplicity = random.Next(1, 3);
                int factorDegree = pair ? 2 : 1;
                if (degree + (factorDegree * multiplicity) > 8)
                {
                    break;
                }

                BigRational real = new(random.Next(-6, 7), random.Next(1, 4));
                UnivariatePolynomial factor;
                if (pair)
                {
                    BigRational imaginary = new(random.Next(1, 5), random.Next(1, 3));
                    // (s - a)^2 + b^2
                    factor = P(1, -2 * real, (real * real) + (imaginary * imaginary));
                    expected.Add((real.ToDouble(), -imaginary.ToDouble(), multiplicity));
                    expected.Add((real.ToDouble(), imaginary.ToDouble(), multiplicity));
                }
                else
                {
                    factor = P(1, -real);
                    expected.Add((real.ToDouble(), 0, multiplicity));
                }

                for (int m = 0; m < multiplicity; m++)
                {
                    polynomial = Times(polynomial, factor);
                }

                degree += factorDegree * multiplicity;
            }

            ImmutableArray<PolynomialRoot> roots = RootFinder.Roots(polynomial);

            // Merge equal expected roots (the same value drawn twice) and compare with what was found.
            var merged = expected.GroupBy(e => (Math.Round(e.Real, 9), Math.Round(e.Imaginary, 9)))
                .Select(g => (g.First().Real, g.First().Imaginary, Count: g.Sum(e => e.Count)))
                .OrderBy(e => Math.Round(e.Real, 9)).ThenBy(e => e.Imaginary).ToArray();
            Assert.True(roots.Length == merged.Length, $"Seed {Seed}, próba {trial}: {polynomial}: znaleziono {roots.Length} pierwiastków zamiast {merged.Length}");
            for (int i = 0; i < merged.Length; i++)
            {
                Assert.True(Complex.Abs(roots[i].Value - new Complex(merged[i].Real, merged[i].Imaginary)) < 1e-9 && roots[i].Multiplicity == merged[i].Count,
                    $"Seed {Seed}, próba {trial}: {polynomial}: pierwiastek {roots[i].Value} (×{roots[i].Multiplicity}) zamiast {merged[i].Real}+{merged[i].Imaginary}j (×{merged[i].Count})");
            }
        }
    }

    [Fact]
    public void PolynomialDivisionAndGcd_Work()
    {
        UnivariatePolynomial a = Times(P(1, 1), P(1, 2));
        UnivariatePolynomial b = Times(P(1, 1), P(1, -3));

        Assert.Equal(P(1, 1), UnivariatePolynomial.Gcd(a, b));
        UnivariatePolynomial quotient = a.DivideWithRemainder(P(1, 1), out UnivariatePolynomial remainder);
        Assert.Equal(P(1, 2), quotient);
        Assert.True(remainder.IsZero);
        Assert.Equal(P(1, 5), P(1, 2, 7).DivideWithRemainder(P(1, -3), out UnivariatePolynomial r) );
        Assert.Equal(P(22), r);
        Assert.Equal(P(1, 0, 0), P(1, 3, 3) - P(3, 3));
        Assert.Throws<DivideByZeroException>(() => a.DivideWithRemainder(UnivariatePolynomial.Zero, out _));
    }
}
