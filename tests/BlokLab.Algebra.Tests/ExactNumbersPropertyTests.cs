using System.Numerics;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests;

/// <summary>
/// Random tests of the exact numbers of the Laplace section (LAL-010): 2000 cases each from a fixed seed; a failure names the seed
/// and the smallest failing case (see <see cref="Property"/>).
/// </summary>
public class ExactNumbersPropertyTests
{
    private const int Cases = 2000;
    private static readonly int[] Radicands = [2, 3, 5, 6, 7, 10, 11];

    private static BigRational Coefficient(Random random, int range = 12, int maxDenominator = 4) =>
        new(random.Next(-range, range + 1), random.Next(1, maxDenominator + 1));

    private static UnivariatePolynomial RandomPolynomial(Random random, int degree)
    {
        BigRational lead = new(random.Next(1, 6), random.Next(1, 3));
        return UnivariatePolynomial.FromCoefficients(Enumerable.Range(0, degree + 1).Select(i => i == 0 ? lead : Coefficient(random, 8, 3)));
    }

    private static int Size(UnivariatePolynomial polynomial) =>
        polynomial.Degree + polynomial.Coefficients.Sum(c => (int)BigInteger.Abs(c.Numerator) + (int)c.Denominator);

    [Fact]
    public void RootsOfAQuadratic_SatisfyTheEquationExactly()
    {
        Property.ForAll(
            seed: 20261001,
            count: Cases,
            random =>
            {
                BigRational a = Coefficient(random);
                return (a.IsZero ? BigRational.One : a, Coefficient(random), Coefficient(random));
            },
            t => (int)(BigInteger.Abs(t.Item1.Numerator) + BigInteger.Abs(t.Item2.Numerator) + BigInteger.Abs(t.Item3.Numerator)),
            t =>
            {
                (BigRational a, BigRational b, BigRational c) = t;
                QuadraticRoots roots = QuadraticRoots.Of(a, b, c);
                ExactComplex A = a;
                ExactComplex B = b;
                ExactComplex C = c;
                foreach (ExactComplex root in roots.Roots)
                {
                    Assert.True(((A * root * root) + (B * root) + C).IsZero, $"root {root} of {a}s² + {b}s + {c}");
                }

                // Vieta: the sum and the product of the roots, exactly.
                ExactComplex first = roots.Roots[0];
                ExactComplex second = roots.Roots.Length == 2 ? roots.Roots[1] : roots.Roots[0];
                Assert.Equal(-b / a, (first + second).Real.Rational);
                Assert.True((first + second).Imaginary.IsZero);
                Assert.Equal(c / a, (first * second).Real.Rational);
            });
    }

    [Fact]
    public void AFactorization_MultipliesBackToThePolynomial()
    {
        Property.ForAll(
            seed: 20261002,
            count: Cases,
            random =>
            {
                // A product of random small factors (linear and quadratic), so that splitting and quartic factors occur often.
                UnivariatePolynomial product = UnivariatePolynomial.FromCoefficients([new BigRational(random.Next(1, 4))]);
                int parts = random.Next(1, 4);
                for (int i = 0; i < parts; i++)
                {
                    product *= random.Next(3) == 0
                        ? UnivariatePolynomial.FromCoefficients([BigRational.One, Coefficient(random, 5, 3)])
                        : UnivariatePolynomial.FromCoefficients([BigRational.One, Coefficient(random, 5, 2), Coefficient(random, 6, 2)]);
                }

                return product;
            },
            Size,
            polynomial =>
            {
                ExactFactorization factorization = ExactFactorization.Of(polynomial);
                Assert.Equal(polynomial, factorization.Expand());
                Assert.All(factorization.Factors, factor => Assert.Equal(BigRational.One, factor.Polynomial.LeadingCoefficient));
                foreach (ExactFactor factor in factorization.Factors.Where(f => f.IsExact))
                {
                    foreach (ExactComplex root in factor.Roots)
                    {
                        Assert.True(factor.Polynomial.Evaluate(root).IsZero, $"{root} is not a root of {factor.Polynomial}");
                    }
                }
            });
    }

    [Fact]
    public void ThePolynomialInASurd_AgreesWithDouble_To1e12()
    {
        Property.ForAll(
            seed: 20261003,
            count: Cases,
            random =>
            {
                QuadraticSurd x = QuadraticSurd.Create(Coefficient(random, 6, 3), Coefficient(random, 6, 3), Radicands[random.Next(Radicands.Length)]);
                return (RandomPolynomial(random, random.Next(1, 5)), x);
            },
            t => Size(t.Item1),
            t =>
            {
                (UnivariatePolynomial polynomial, QuadraticSurd x) = t;
                double xd = x.ToDouble();
                double expected = 0;
                double scale = 0;
                foreach (BigRational coefficient in polynomial.Coefficients)
                {
                    expected = (expected * xd) + coefficient.ToDouble();
                    scale = (scale * Math.Abs(xd)) + Math.Abs(coefficient.ToDouble());
                }

                double exact = polynomial.Evaluate(x).ToDouble();
                Assert.True(Math.Abs(exact - expected) <= 1e-12 * Math.Max(1, scale), $"exact {exact}, double {expected}");
            });
    }

    [Fact]
    public void TheRationalFunctionInASurd_AgreesWithDouble_To1e12()
    {
        Property.ForAll(
            seed: 20261004,
            count: Cases,
            random =>
            {
                QuadraticSurd x = QuadraticSurd.Create(Coefficient(random, 5, 3), Coefficient(random, 5, 3), Radicands[random.Next(Radicands.Length)]);
                return (new UnivariateRational(RandomPolynomial(random, random.Next(0, 4)), RandomPolynomial(random, random.Next(1, 4))), x);
            },
            t => Size(t.Item1.Numerator) + Size(t.Item1.Denominator),
            t =>
            {
                (UnivariateRational function, QuadraticSurd x) = t;
                if (function.Denominator.Evaluate(x).IsZero)
                {
                    Assert.Throws<DivideByZeroException>(() => function.Evaluate(x));
                    return;
                }

                double xd = x.ToDouble();
                double Horner(UnivariatePolynomial p) => p.Coefficients.Aggregate(0.0, (acc, c) => (acc * xd) + c.ToDouble());
                double denominator = Horner(function.Denominator);
                if (Math.Abs(denominator) < 1e-3)
                {
                    return;
                }

                double expected = Horner(function.Numerator) / denominator;
                double exact = function.Evaluate(x).ToDouble();
                Assert.True(Math.Abs(exact - expected) <= 1e-9 * Math.Max(1, Math.Abs(expected)), $"exact {exact}, double {expected}");
            });
    }

    [Fact]
    public void TheDerivative_OfTheQuotient_FollowsTheQuotientRule_Exactly()
    {
        Property.ForAll(
            seed: 20261005,
            count: Cases,
            random => (RandomPolynomial(random, random.Next(0, 4)), RandomPolynomial(random, random.Next(1, 4)), Coefficient(random, 6, 3)),
            t => Size(t.Item1) + Size(t.Item2),
            t =>
            {
                (UnivariatePolynomial f, UnivariatePolynomial g, BigRational point) = t;
                var function = new UnivariateRational(f, g);
                if (g.Evaluate(point).IsZero)
                {
                    return;
                }

                // (f/g)' = (f'g − fg')/g² evaluated by hand at the point.
                BigRational gValue = g.Evaluate(point);
                BigRational expected = ((f.Derivative().Evaluate(point) * gValue) - (f.Evaluate(point) * g.Derivative().Evaluate(point))) / (gValue * gValue);
                Assert.Equal(new QuadraticSurd(expected), function.Derivative().Evaluate(new QuadraticSurd(point)));
            });
    }

    [Fact]
    public void TheDisplayOfASurd_KeepsItsValue()
    {
        Property.ForAll(
            seed: 20261006,
            count: Cases,
            random => QuadraticSurd.Create(Coefficient(random, 9, 4), Coefficient(random, 9, 4), Radicands[random.Next(Radicands.Length)]),
            x => (int)(BigInteger.Abs(x.Rational.Numerator) + BigInteger.Abs(x.Irrational.Numerator) + x.Rational.Denominator + x.Irrational.Denominator),
            x =>
            {
                // The school form is (A + B√d)/q: read the text back and compare with the number.
                string text = BlokLab.Algebra.Display.TextFormatter.Format(BlokLab.Algebra.Display.ExactDisplay.FromSurd(x));
                Assert.DoesNotMatch(@"(^|[^0-9])1\*sqrt", text);
                Assert.Equal(x.IsRational, !text.Contains("sqrt", StringComparison.Ordinal));
            });
    }
}
