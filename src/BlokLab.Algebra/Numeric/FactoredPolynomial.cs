using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Numeric;

/// <summary>
/// A polynomial written as a product over the rationals: a constant, linear factors of its rational roots (with powers)
/// and the rest as factors without rational roots, for example <c>s(s + 1)(s + 2)</c> or <c>(s + 1)²(s² + 2s + 5)</c>.
/// Every factor has integer coefficients without a common divisor and a positive leading coefficient; the constant takes the rest.
/// </summary>
public sealed class FactoredPolynomial
{
    private FactoredPolynomial(BigRational constant, ImmutableArray<PolynomialFactor> factors)
    {
        Constant = constant;
        Factors = factors;
    }

    /// <summary>The constant in front of the product.</summary>
    public BigRational Constant { get; }

    /// <summary>The factors: linear ones first (the larger root first), then by degree.</summary>
    public ImmutableArray<PolynomialFactor> Factors { get; }

    /// <summary>Factors a polynomial.</summary>
    /// <param name="polynomial">The polynomial, not zero.</param>
    /// <exception cref="ArgumentException">The polynomial is zero.</exception>
    public static FactoredPolynomial Of(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.IsZero)
        {
            throw new ArgumentException("Wielomianu zerowego nie rozkłada się na czynniki.", nameof(polynomial));
        }

        List<(PolynomialFactor Factor, BigRational Root, bool Linear)> found = [];
        foreach ((UnivariatePolynomial part, int multiplicity) in RootFinder.SquareFreeParts(polynomial))
        {
            UnivariatePolynomial rest = part;
            foreach (BigRational root in RootFinder.RationalRoots(ref rest))
            {
                // r = p/q gives the factor (q·s − p).
                UnivariatePolynomial linear = UnivariatePolynomial.FromCoefficients([root.Denominator, -root.Numerator]);
                found.Add((new PolynomialFactor(linear, multiplicity), root, true));
            }

            if (rest.Degree >= 1)
            {
                UnivariatePolynomial primitive = UnivariatePolynomial.FromCoefficients(rest.ToIntegerCoefficients(out _).Select(c => new BigRational(c)));
                found.Add((new PolynomialFactor(primitive, multiplicity), BigRational.Zero, false));
            }
        }

        ImmutableArray<PolynomialFactor> factors =
        [
            .. found.Where(item => item.Linear).OrderByDescending(item => item.Root).Select(item => item.Factor),
            .. found.Where(item => !item.Linear).Select(item => item.Factor)
                .OrderBy(factor => factor.Polynomial.Degree)
                .ThenBy(factor => factor.Polynomial, CoefficientOrder.Instance),
        ];
        UnivariatePolynomial product = factors.Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));
        return new FactoredPolynomial(polynomial.LeadingCoefficient / product.LeadingCoefficient, factors);
    }

    /// <summary>Multiplies everything out again.</summary>
    public UnivariatePolynomial Expand() =>
        Factors.Aggregate(UnivariatePolynomial.FromCoefficients([Constant]), (acc, factor) => acc * factor.Polynomial.Pow(factor.Power));

    /// <summary>The product as a display tree: <c>s(s + 1)(s + 2)</c>, <c>(s + 1)²(s² + 2s + 5)</c>, a negative constant as a minus before the product.</summary>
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

        foreach (PolynomialFactor factor in Factors)
        {
            MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(variable));
            bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero && factor.Polynomial.Coefficients[0] == BigRational.One;
            // A lone factor needs no parentheses.
            bool alone = Factors.Length == 1 && factor.Power == 1 && magnitude == BigRational.One;
            MathNode node = bare || alone ? inner : new MathNode.Group(inner);
            parts.Add(factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power)));
        }

        MathNode product = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        return Constant.Sign < 0 ? MathNode.Negate(product) : product;
    }

    private sealed class CoefficientOrder : IComparer<UnivariatePolynomial>
    {
        public static CoefficientOrder Instance { get; } = new();

        public int Compare(UnivariatePolynomial? x, UnivariatePolynomial? y)
        {
            for (int i = 0; i < x!.Coefficients.Length && i < y!.Coefficients.Length; i++)
            {
                int result = x.Coefficients[i].CompareTo(y.Coefficients[i]);
                if (result != 0)
                {
                    return result;
                }
            }

            return 0;
        }
    }
}
