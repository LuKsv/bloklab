using System.Collections.Immutable;
using System.Numerics;
using System.Text;

namespace BlokLab.Algebra.Numeric;

/// <summary>
/// Immutable dense polynomial in one variable with exact rational coefficients, stored from the highest power down
/// (<c>c[0]·x^n + … + c[n]</c>). The first coefficient is never zero; the zero polynomial has no coefficients.
/// </summary>
public sealed class UnivariatePolynomial : IEquatable<UnivariatePolynomial>
{
    private readonly ImmutableArray<BigRational> _coefficients;

    private UnivariatePolynomial(ImmutableArray<BigRational> coefficients) => _coefficients = coefficients;

    /// <summary>The zero polynomial.</summary>
    public static UnivariatePolynomial Zero { get; } = new([]);

    /// <summary>Coefficients from the highest power down to the constant term; empty for zero.</summary>
    public ImmutableArray<BigRational> Coefficients => _coefficients;

    /// <summary>Degree of the polynomial; -1 for zero.</summary>
    public int Degree => _coefficients.Length - 1;

    /// <summary>Whether this is the zero polynomial.</summary>
    public bool IsZero => _coefficients.IsEmpty;

    /// <summary>The coefficient of the highest power (zero for the zero polynomial).</summary>
    public BigRational LeadingCoefficient => _coefficients.IsEmpty ? BigRational.Zero : _coefficients[0];

    /// <summary>Builds a polynomial from coefficients listed from the highest power down; leading zeros are dropped.</summary>
    /// <param name="coefficients">Coefficients, highest power first.</param>
    public static UnivariatePolynomial FromCoefficients(IEnumerable<BigRational> coefficients)
    {
        ArgumentNullException.ThrowIfNull(coefficients);
        ImmutableArray<BigRational> all = [.. coefficients];
        int start = 0;
        while (start < all.Length && all[start].IsZero)
        {
            start++;
        }

        return start == all.Length ? Zero : new UnivariatePolynomial(start == 0 ? all : [.. all.Skip(start)]);
    }

    /// <summary>Converts a polynomial in the single symbol <paramref name="variable"/> (other symbols are not allowed).</summary>
    /// <param name="polynomial">The polynomial.</param>
    /// <param name="variable">The variable.</param>
    /// <exception cref="ArgumentException">The polynomial contains a symbol other than <paramref name="variable"/>.</exception>
    public static UnivariatePolynomial FromPolynomial(Polynomial polynomial, Symbol variable)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        ArgumentNullException.ThrowIfNull(variable);
        if (polynomial.Variables.Any(symbol => symbol != variable))
        {
            throw new ArgumentException($"The polynomial contains symbols other than {variable}.", nameof(polynomial));
        }

        return FromCoefficients(polynomial.CoefficientsIn(variable).Select(c => c.IsZero ? BigRational.Zero : c.Terms[0].Coefficient));
    }

    /// <summary>Converts back to a sparse polynomial in <paramref name="variable"/>.</summary>
    /// <param name="variable">The variable.</param>
    public Polynomial ToPolynomial(Symbol variable)
    {
        ArgumentNullException.ThrowIfNull(variable);
        return Polynomial.FromTerms(_coefficients.Select((coefficient, index) =>
            (Monomial.Of(variable, Degree - index), coefficient)).Where(t => !t.coefficient.IsZero).Select(t => (t.Item1, t.coefficient)));
    }

    /// <summary>Exact value at <paramref name="x"/> by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    public BigRational Evaluate(BigRational x)
    {
        BigRational result = BigRational.Zero;
        foreach (BigRational coefficient in _coefficients)
        {
            result = (result * x) + coefficient;
        }

        return result;
    }

    /// <summary>Approximate complex value at <paramref name="x"/> by Horner's scheme (numerical part, uses floating point).</summary>
    /// <param name="x">The argument.</param>
    public Complex Evaluate(Complex x)
    {
        Complex result = Complex.Zero;
        foreach (BigRational coefficient in _coefficients)
        {
            result = (result * x) + coefficient.ToDouble();
        }

        return result;
    }

    /// <summary>The derivative.</summary>
    public UnivariatePolynomial Derivative() =>
        Degree < 1 ? Zero : FromCoefficients(_coefficients.Take(Degree).Select((coefficient, index) => coefficient * (Degree - index)));

    /// <summary>
    /// Splits the polynomial as <c>factor · integer polynomial</c>: the integer coefficients have no common divisor
    /// and keep the sign of the original; <c>factor</c> is a positive rational.
    /// </summary>
    /// <param name="factor">The positive rational factor (1 for zero).</param>
    /// <returns>Integer coefficients from the highest power down.</returns>
    public ImmutableArray<BigInteger> ToIntegerCoefficients(out BigRational factor)
    {
        if (IsZero)
        {
            factor = BigRational.One;
            return [];
        }

        BigInteger lcm = BigInteger.One;
        foreach (BigRational coefficient in _coefficients)
        {
            lcm = lcm / BigInteger.GreatestCommonDivisor(lcm, coefficient.Denominator) * coefficient.Denominator;
        }

        ImmutableArray<BigInteger> scaled = [.. _coefficients.Select(c => (c.Numerator * (lcm / c.Denominator)))];
        BigInteger gcd = scaled.Aggregate(BigInteger.Zero, (a, b) => BigInteger.GreatestCommonDivisor(a, b));
        factor = new BigRational(gcd, lcm);
        return [.. scaled.Select(c => c / gcd)];
    }

    /// <inheritdoc />
    public bool Equals(UnivariatePolynomial? other) => other is not null && _coefficients.SequenceEqual(other._coefficients);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as UnivariatePolynomial);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = new();
        foreach (BigRational coefficient in _coefficients)
        {
            hash.Add(coefficient);
        }

        return hash.ToHashCode();
    }

    /// <summary>Equality of polynomials.</summary>
    public static bool operator ==(UnivariatePolynomial? left, UnivariatePolynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Inequality of polynomials.</summary>
    public static bool operator !=(UnivariatePolynomial? left, UnivariatePolynomial? right) => !(left == right);

    /// <inheritdoc />
    public override string ToString()
    {
        if (IsZero)
        {
            return "0";
        }

        StringBuilder text = new();
        for (int index = 0; index < _coefficients.Length; index++)
        {
            BigRational c = _coefficients[index];
            if (c.IsZero)
            {
                continue;
            }

            int power = Degree - index;
            text.Append(text.Length == 0 ? (c.Sign < 0 ? "-" : string.Empty) : (c.Sign < 0 ? " - " : " + "));
            BigRational abs = c.Abs();
            if (power == 0 || abs != BigRational.One)
            {
                text.Append(abs);
            }

            if (power > 0)
            {
                text.Append(power == 1 ? "x" : $"x^{power}");
            }
        }

        return text.ToString();
    }
}
