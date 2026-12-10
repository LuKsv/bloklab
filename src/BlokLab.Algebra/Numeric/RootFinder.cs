using System.Collections.Immutable;
using System.Numerics;

namespace BlokLab.Algebra.Numeric;

/// <summary>
/// Roots of a polynomial with rational coefficients. The polynomial is first split exactly into parts without repeated
/// roots (Yun's algorithm), so multiplicities are exact; rational roots are found exactly (rational root theorem), the
/// rest by the Aberth–Ehrlich method (quadratics by the formula). Conjugate pairs come out exactly conjugate.
/// </summary>
public static class RootFinder
{
    private const int MaximumIterations = 500;
    private const double Tolerance = 1e-15;
    private const int DivisorSearchLimit = 1_000_000;

    /// <summary>All roots, sorted by real part and then by imaginary part.</summary>
    /// <param name="polynomial">The polynomial, not zero.</param>
    /// <returns>The roots with multiplicities; empty for a constant.</returns>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    public static ImmutableArray<PolynomialRoot> Roots(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.IsZero)
        {
            throw new ArgumentException("Wielomian zerowy ma każdą liczbę za pierwiastek.", nameof(polynomial));
        }

        List<PolynomialRoot> roots = [];
        foreach ((UnivariatePolynomial part, int multiplicity) in SquareFreeParts(polynomial))
        {
            RootsOfSquareFree(part, multiplicity, roots);
        }

        // Real parts that differ only by rounding noise count as equal, so conjugates and roots on a vertical line sort by imaginary part.
        return [.. roots.OrderBy(root => Math.Round(root.Value.Real, 9)).ThenBy(root => root.Value.Imaginary)];
    }

    // Yun's algorithm: p = Π part_i^i, the parts square-free and pairwise coprime.
    internal static List<(UnivariatePolynomial Part, int Multiplicity)> SquareFreeParts(UnivariatePolynomial polynomial)
    {
        List<(UnivariatePolynomial, int)> parts = [];
        UnivariatePolynomial derivative = polynomial.Derivative();
        UnivariatePolynomial common = UnivariatePolynomial.Gcd(polynomial, derivative);
        UnivariatePolynomial w = polynomial.DivideWithRemainder(common, out _);
        UnivariatePolynomial y = derivative.DivideWithRemainder(common, out _);
        for (int index = 1; w.Degree > 0; index++)
        {
            UnivariatePolynomial z = y - w.Derivative();
            UnivariatePolynomial g = UnivariatePolynomial.Gcd(w, z);
            if (g.Degree > 0)
            {
                parts.Add((g, index));
            }

            w = w.DivideWithRemainder(g, out _);
            y = z.DivideWithRemainder(g, out _);
        }

        return parts;
    }

    private static void RootsOfSquareFree(UnivariatePolynomial part, int multiplicity, List<PolynomialRoot> roots)
    {
        UnivariatePolynomial rest = part;
        foreach (BigRational root in RationalRoots(ref rest))
        {
            roots.Add(new PolynomialRoot(new Complex(root.ToDouble(), 0), multiplicity, root));
        }

        switch (rest.Degree)
        {
            case <= 0:
                return;
            case 2:
                AddQuadratic(rest, multiplicity, roots);
                return;
            default:
                AddAberth(rest, multiplicity, roots);
                return;
        }
    }

    // Finds the rational roots of a square-free polynomial exactly and removes them from it.
    internal static List<BigRational> RationalRoots(ref UnivariatePolynomial polynomial)
    {
        List<BigRational> found = [];
        var integers = polynomial.ToIntegerCoefficients(out _);
        UnivariatePolynomial current = UnivariatePolynomial.FromCoefficients(integers.Select(c => new BigRational(c)));
        UnivariatePolynomial x = UnivariatePolynomial.FromCoefficients([BigRational.One, BigRational.Zero]);

        // The root 0 first (the constant term vanishes).
        if (current.Degree >= 1 && current.Coefficients[^1].IsZero)
        {
            found.Add(BigRational.Zero);
            current = current.DivideWithRemainder(x, out _);
        }

        if (current.Degree >= 1)
        {
            BigInteger last = BigInteger.Abs(current.Coefficients[^1].Numerator);
            BigInteger first = BigInteger.Abs(current.Coefficients[0].Numerator);
            if (last <= DivisorSearchLimit && first <= DivisorSearchLimit)
            {
                foreach (BigInteger numerator in Divisors((int)last))
                {
                    foreach (BigInteger denominator in Divisors((int)first))
                    {
                        if (BigInteger.GreatestCommonDivisor(numerator, denominator) != 1)
                        {
                            continue;
                        }

                        foreach (int sign in new[] { 1, -1 })
                        {
                            BigRational candidate = new(sign * numerator, denominator);
                            if (current.Degree >= 1 && current.Evaluate(candidate).IsZero)
                            {
                                found.Add(candidate);
                                current = current.DivideWithRemainder(UnivariatePolynomial.FromCoefficients([BigRational.One, -candidate]), out _);
                            }
                        }
                    }
                }
            }
        }

        polynomial = current;
        return found;
    }

    private static IEnumerable<BigInteger> Divisors(int number)
    {
        for (int divisor = 1; (long)divisor * divisor <= number; divisor++)
        {
            if (number % divisor == 0)
            {
                yield return divisor;
                if (divisor != number / divisor)
                {
                    yield return number / divisor;
                }
            }
        }
    }

    private static void AddQuadratic(UnivariatePolynomial quadratic, int multiplicity, List<PolynomialRoot> roots)
    {
        BigRational a = quadratic.Coefficients[0];
        BigRational b = quadratic.Coefficients[1];
        BigRational c = quadratic.Coefficients[2];
        BigRational discriminant = (b * b) - (4 * a * c);
        double real = (-b / (2 * a)).ToDouble();
        double spread = Math.Sqrt(Math.Abs(discriminant.ToDouble())) / (2 * Math.Abs(a.ToDouble()));
        if (discriminant.Sign < 0)
        {
            roots.Add(new PolynomialRoot(new Complex(real, -spread), multiplicity, null));
            roots.Add(new PolynomialRoot(new Complex(real, spread), multiplicity, null));
        }
        else
        {
            roots.Add(new PolynomialRoot(new Complex(real - spread, 0), multiplicity, null));
            roots.Add(new PolynomialRoot(new Complex(real + spread, 0), multiplicity, null));
        }
    }

    // Aberth–Ehrlich iteration on a square-free polynomial of degree >= 3 with real coefficients.
    private static void AddAberth(UnivariatePolynomial polynomial, int multiplicity, List<PolynomialRoot> roots)
    {
        int degree = polynomial.Degree;
        UnivariatePolynomial derivative = polynomial.Derivative();
        double lead = Math.Abs(polynomial.LeadingCoefficient.ToDouble());
        double radius = 1 + polynomial.Coefficients.Skip(1).Max(c => Math.Abs(c.ToDouble()) / lead);
        radius = Math.Min(radius, 1 + polynomial.Coefficients.Skip(1).Select((c, i) => Math.Pow(Math.Abs(c.ToDouble()) / lead, 1.0 / (i + 1))).Max());
        // Starting points on a circle with a different turn and spread on every attempt; two roots that came out as one
        // (a square-free polynomial has none) mean a bad start, so the next attempt starts again from elsewhere.
        Complex[] z = [];
        for (int attempt = 0; attempt < 8; attempt++)
        {
            z = new Complex[degree];
            for (int k = 0; k < degree; k++)
            {
                double spread = 1 + (0.15 * attempt * ((k % 3) - 1) / 2.0);
                z[k] = Complex.FromPolarCoordinates(radius * spread, (2 * Math.PI * k / degree) + 0.4 + (0.37 * attempt));
            }

            Iterate(polynomial, derivative, z);
            double size = 1 + z.Max(r => r.Magnitude);
            bool distinct = true;
            for (int i = 0; i < degree && distinct; i++)
            {
                for (int j = i + 1; j < degree; j++)
                {
                    if ((z[i] - z[j]).Magnitude < 1e-7 * size)
                    {
                        distinct = false;
                        break;
                    }
                }
            }

            if (distinct)
            {
                break;
            }
        }

        // Real coefficients: real roots have no imaginary part, the others come in exactly conjugate pairs.
        double scale = 1 + z.Max(r => r.Magnitude);
        for (int k = 0; k < z.Length; k++)
        {
            // A real part this small is rounding noise: a purely imaginary root has exactly 0.
            if (Math.Abs(z[k].Real) < 1e-12 * scale)
            {
                z[k] = new Complex(0, z[k].Imaginary);
            }
        }

        List<Complex> upper = [.. z.Where(r => r.Imaginary > 1e-9 * scale)];
        foreach (Complex r in z.Where(r => Math.Abs(r.Imaginary) <= 1e-9 * scale))
        {
            roots.Add(new PolynomialRoot(new Complex(r.Real, 0), multiplicity, null));
        }

        foreach (Complex r in upper)
        {
            roots.Add(new PolynomialRoot(r, multiplicity, null));
            roots.Add(new PolynomialRoot(Complex.Conjugate(r), multiplicity, null));
        }
    }

    private static void Iterate(UnivariatePolynomial polynomial, UnivariatePolynomial derivative, Complex[] z)
    {
        int degree = z.Length;
        for (int iteration = 0; iteration < MaximumIterations; iteration++)
        {
            bool done = true;
            for (int k = 0; k < degree; k++)
            {
                Complex value = polynomial.Evaluate(z[k]);
                Complex slope = derivative.Evaluate(z[k]);
                if (slope == Complex.Zero)
                {
                    z[k] += 1e-8;
                    done = false;
                    continue;
                }

                Complex newton = value / slope;
                Complex sum = Complex.Zero;
                for (int j = 0; j < degree; j++)
                {
                    if (j != k)
                    {
                        sum += 1 / (z[k] - z[j]);
                    }
                }

                Complex step = newton / (1 - (newton * sum));
                z[k] -= step;
                if (step.Magnitude > Tolerance * (1 + z[k].Magnitude))
                {
                    done = false;
                }
            }

            if (done)
            {
                break;
            }
        }
    }
}
