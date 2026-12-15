using System.Collections.Immutable;
using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// The exact roots of a·s² + b·s + c (LAL-003): the discriminant Δ = b² − 4ac, √|Δ| simplified (√72 = 6√2), and the roots
/// as <see cref="ExactComplex"/>. Real roots are rational or of the form p + q√d; complex ones are σ ± jω with an exact ω.
/// </summary>
public sealed class QuadraticRoots
{
    private QuadraticRoots(
        BigRational a,
        BigRational b,
        BigRational c,
        BigRational discriminant,
        QuadraticRootsKind kind,
        QuadraticSurd sqrtOfAbsoluteDiscriminant,
        ImmutableArray<ExactComplex> roots)
    {
        A = a;
        B = b;
        C = c;
        Discriminant = discriminant;
        Kind = kind;
        SqrtOfAbsoluteDiscriminant = sqrtOfAbsoluteDiscriminant;
        Roots = roots;
    }

    /// <summary>The coefficient of s² (not zero).</summary>
    public BigRational A { get; }

    /// <summary>The coefficient of s.</summary>
    public BigRational B { get; }

    /// <summary>The constant term.</summary>
    public BigRational C { get; }

    /// <summary>The discriminant Δ = b² − 4ac.</summary>
    public BigRational Discriminant { get; }

    /// <summary>Two real roots, a double one or a complex pair.</summary>
    public QuadraticRootsKind Kind { get; }

    /// <summary>√|Δ|, simplified, e.g. 6√2 for Δ = ±72.</summary>
    public QuadraticSurd SqrtOfAbsoluteDiscriminant { get; }

    /// <summary>
    /// The roots: two real roots in ascending order; one root for a double root (with multiplicity 2, listed once);
    /// for a complex pair the root with the positive imaginary part first, then its conjugate.
    /// </summary>
    public ImmutableArray<ExactComplex> Roots { get; }

    /// <summary>The real part σ = −b/(2a), the same for both roots of a complex pair.</summary>
    public BigRational Sigma => -B / (2 * A);

    /// <summary>The frequency ω = √(−Δ)/(2|a|) of a complex pair (positive); zero when the roots are real.</summary>
    public QuadraticSurd Omega => Kind == QuadraticRootsKind.Complex ? SqrtOfAbsoluteDiscriminant / new QuadraticSurd(2 * A.Abs()) : QuadraticSurd.Zero;

    /// <summary>The discriminant written out for the solution, e.g. <c>Δ = b² − 4ac = 4² − 4·1·13 = −36</c>.</summary>
    public string DiscriminantStep =>
        $"Δ = b² − 4ac = {Show(B)}² − 4·{Show(A)}·{Show(C)} = {Discriminant}";

    /// <summary>Finds the roots of a·s² + b·s + c exactly.</summary>
    /// <exception cref="ArgumentException">a is zero (the polynomial is not quadratic).</exception>
    public static QuadraticRoots Of(BigRational a, BigRational b, BigRational c)
    {
        if (a.IsZero)
        {
            throw new ArgumentException("The coefficient of s² must not be zero.", nameof(a));
        }

        BigRational delta = (b * b) - (4 * a * c);
        QuadraticSurd root = QuadraticSurd.Sqrt(delta.Abs());
        BigRational twoA = 2 * a;
        QuadraticSurd sigma = new(-b / twoA);

        if (delta.IsZero)
        {
            return new QuadraticRoots(a, b, c, delta, QuadraticRootsKind.Double, root, [sigma]);
        }

        // (−b ± √Δ)/(2a): a negative 2a swaps the order of the two values.
        QuadraticSurd half = root / new QuadraticSurd(twoA.Abs());
        if (delta.Sign < 0)
        {
            return new QuadraticRoots(
                a,
                b,
                c,
                delta,
                QuadraticRootsKind.Complex,
                root,
                [new ExactComplex(sigma, half), new ExactComplex(sigma, -half)]);
        }

        return new QuadraticRoots(
            a,
            b,
            c,
            delta,
            QuadraticRootsKind.TwoReal,
            root,
            [new ExactComplex(sigma - half, QuadraticSurd.Zero), new ExactComplex(sigma + half, QuadraticSurd.Zero)]);
    }

    /// <summary>Finds the roots of a polynomial of degree 2 given as <paramref name="polynomial"/>.</summary>
    /// <exception cref="ArgumentException">The polynomial is not of degree 2.</exception>
    public static QuadraticRoots Of(Numeric.UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        if (polynomial.Degree != 2)
        {
            throw new ArgumentException("The polynomial must have degree 2.", nameof(polynomial));
        }

        return Of(polynomial.Coefficients[0], polynomial.Coefficients[1], polynomial.Coefficients[2]);
    }

    private static string Show(BigRational value) => value.Sign < 0 ? $"({value})" : value.ToString();
}
