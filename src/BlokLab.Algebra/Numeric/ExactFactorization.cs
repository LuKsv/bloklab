using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A polynomial as it is written in a textbook before a partial-fraction expansion (LAL-004): the leading coefficient
/// in front and monic factors, e.g. 3s + 1 = 3(s + 1/3). Factors without rational roots are split further:
/// a quadratic one into its exact roots (irrational real ones p ± q√d or a complex pair σ ± jω, by <see cref="QuadraticRoots"/>),
/// a quartic one into two rational quadratics when it splits (s⁴ + 4 = (s² − 2s + 2)(s² + 2s + 2)). What cannot be written
/// exactly (for example s³ + s + 1) stays as one factor of kind <see cref="ExactFactorKind.Approximate"/>, so
/// <see cref="IsExact"/> is false and the result must be marked as approximate.
/// </summary>
public sealed class ExactFactorization
{
    private const long DivisorSearchLimit = 1_000_000_000_000;

    private ExactFactorization(BigRational constant, ImmutableArray<ExactFactor> factors)
    {
        Constant = constant;
        Factors = factors;
    }

    /// <summary>The constant in front: the leading coefficient of the polynomial.</summary>
    public BigRational Constant { get; }

    /// <summary>The monic factors: rational roots first (the larger root first), then irrational real pairs, complex pairs and approximate factors.</summary>
    public ImmutableArray<ExactFactor> Factors { get; }

    /// <summary>False when some factor has only approximate roots.</summary>
    public bool IsExact => Factors.All(factor => factor.IsExact);

    /// <summary>Factors <paramref name="polynomial"/>.</summary>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    public static ExactFactorization Of(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        FactoredPolynomial rational = FactoredPolynomial.Of(polynomial);
        List<(int Rank, int Index, ExactFactor Factor)> found = [];
        foreach (PolynomialFactor factor in rational.Factors)
        {
            UnivariatePolynomial monic = factor.Polynomial.Monic();
            foreach (UnivariatePolynomial part in factor.Polynomial.Degree == 4 ? SplitQuartic(factor.Polynomial) : [monic])
            {
                ExactFactor classified = Classify(part.Monic(), factor.Power);
                found.Add(((int)classified.Kind, found.Count, classified));
            }
        }

        ImmutableArray<ExactFactor> factors = [.. found.OrderBy(item => item.Rank).ThenBy(item => item.Index).Select(item => item.Factor)];
        return new ExactFactorization(polynomial.LeadingCoefficient, factors);
    }

    /// <summary>Multiplies everything out again (an approximate factor is multiplied as its monic polynomial).</summary>
    public UnivariatePolynomial Expand() =>
        Factors.Aggregate(UnivariatePolynomial.FromCoefficients([Constant]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));

    /// <summary>The product as a display tree: <c>3(s + 1/3)</c>, <c>(s + 2)²(s² + 4s + 13)</c>; a negative constant as a minus before the product.</summary>
    /// <param name="variable">The symbol of the variable (usually <c>s</c>).</param>
    public MathNode ToMathNode(Symbol variable)
    {
        ArgumentNullException.ThrowIfNull(variable);
        List<MathNode> parts = [];
        BigRational magnitude = Constant.Abs();
        if (magnitude != BigRational.One || Factors.IsEmpty)
        {
            parts.Add(new MathNode.Number(magnitude));
        }

        foreach (ExactFactor factor in Factors)
        {
            MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(variable));
            bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero;
            bool alone = Factors.Length == 1 && factor.Power == 1 && magnitude == BigRational.One;
            MathNode node = bare || alone ? inner : new MathNode.Group(inner);
            parts.Add(factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power)));
        }

        MathNode product = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        return Constant.Sign < 0 ? MathNode.Negate(product) : product;
    }

    private static ExactFactor Classify(UnivariatePolynomial monic, int power)
    {
        switch (monic.Degree)
        {
            case 1:
                return new ExactFactor(monic, power, ExactFactorKind.RationalRoot, [new ExactComplex(new QuadraticSurd(-monic.Coefficients[1]), QuadraticSurd.Zero)], []);
            case 2:
                QuadraticRoots roots = QuadraticRoots.Of(monic);
                return new ExactFactor(
                    monic,
                    power,
                    roots.Kind == QuadraticRootsKind.Complex ? ExactFactorKind.ComplexPair : roots.Kind == QuadraticRootsKind.TwoReal && roots.Roots.All(root => root.Real.IsRational) ? ExactFactorKind.RationalRoot : ExactFactorKind.IrrationalRealRoots,
                    roots.Roots,
                    []);
            default:
                return new ExactFactor(monic, power, ExactFactorKind.Approximate, [], [.. RootFinder.Roots(monic).SelectMany(root => Enumerable.Repeat(root.Value, root.Multiplicity))]);
        }
    }

    // A quartic without rational roots split into two quadratics with rational coefficients, or itself when it does not split.
    private static IEnumerable<UnivariatePolynomial> SplitQuartic(UnivariatePolynomial quartic)
    {
        ImmutableArray<BigInteger> coefficients = quartic.ToIntegerCoefficients(out _);
        BigInteger lead = coefficients[0];
        BigInteger constant = coefficients[4];
        BigRational a3 = new(coefficients[1]);
        BigRational a2 = new(coefficients[2]);
        BigRational a1 = new(coefficients[3]);
        if (constant.IsZero || BigInteger.Abs(constant) > DivisorSearchLimit || BigInteger.Abs(lead) > DivisorSearchLimit)
        {
            return [quartic];
        }

        foreach (BigInteger l1 in Divisors(BigInteger.Abs(lead)))
        {
            BigInteger l2 = lead / l1;
            foreach (BigInteger c1 in Divisors(BigInteger.Abs(constant)).SelectMany(d => new[] { d, -d }))
            {
                BigInteger c2 = constant / c1;
                foreach (BigRational p1 in CandidatesForP1(new BigRational(l1), new BigRational(l2), new BigRational(c1), new BigRational(c2), a3, a2, a1))
                {
                    BigRational p2 = (a3 - (new BigRational(l2) * p1)) / new BigRational(l1);
                    UnivariatePolynomial first = UnivariatePolynomial.FromCoefficients([new BigRational(l1), p1, new BigRational(c1)]);
                    UnivariatePolynomial second = UnivariatePolynomial.FromCoefficients([new BigRational(l2), p2, new BigRational(c2)]);
                    if (first.Degree == 2 && second.Degree == 2 && (first * second) == quartic)
                    {
                        return [first, second];
                    }
                }
            }
        }

        return [quartic];
    }

    // The coefficient p1 of s in the first quadratic factor, from the s and s² coefficients of the product.
    private static IEnumerable<BigRational> CandidatesForP1(
        BigRational l1,
        BigRational l2,
        BigRational c1,
        BigRational c2,
        BigRational a3,
        BigRational a2,
        BigRational a1)
    {
        BigRational k = c2 - (c1 * l2 / l1);
        BigRational right = a1 - (c1 * a3 / l1);
        if (!k.IsZero)
        {
            yield return right / k;
            yield break;
        }

        if (!right.IsZero)
        {
            yield break;
        }

        // The s coefficient says nothing: use the s² coefficient, l1c2 + l2c1 + p1·p2 = a2 with p2 = (a3 − l2p1)/l1.
        BigRational rest = a2 - (l1 * c2) - (l2 * c1);
        QuadraticRoots roots = QuadraticRoots.Of(-l2 / l1, a3 / l1, -rest);
        foreach (ExactComplex root in roots.Roots)
        {
            if (root.IsReal && root.Real.IsRational)
            {
                yield return root.Real.Rational;
            }
        }
    }

    private static IEnumerable<BigInteger> Divisors(BigInteger n)
    {
        List<BigInteger> result = [];
        for (BigInteger i = 1; i * i <= n; i++)
        {
            if ((n % i).IsZero)
            {
                result.Add(i);
                if (i * i != n)
                {
                    result.Add(n / i);
                }
            }
        }

        return result;
    }
}
