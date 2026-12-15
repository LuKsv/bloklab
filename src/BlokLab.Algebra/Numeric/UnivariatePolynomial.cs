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

    /// <summary>Exact value at <paramref name="x"/> (a number a + b√d) by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    public QuadraticSurd Evaluate(QuadraticSurd x)
    {
        QuadraticSurd result = QuadraticSurd.Zero;
        foreach (BigRational coefficient in _coefficients)
        {
            result = (result * x) + new QuadraticSurd(coefficient);
        }

        return result;
    }

    /// <summary>Exact value at the complex number <paramref name="x"/> by Horner's scheme.</summary>
    /// <param name="x">The argument.</param>
    public ExactComplex Evaluate(ExactComplex x)
    {
        ExactComplex result = ExactComplex.Zero;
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

    /// <summary>Divides with remainder: <c>this = quotient · divisor + remainder</c> with the remainder of a lower degree than the divisor.</summary>
    /// <param name="divisor">The divisor, not zero.</param>
    /// <param name="remainder">The remainder.</param>
    /// <returns>The quotient.</returns>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    public UnivariatePolynomial DivideWithRemainder(UnivariatePolynomial divisor, out UnivariatePolynomial remainder)
    {
        ArgumentNullException.ThrowIfNull(divisor);
        if (divisor.IsZero)
        {
            throw new DivideByZeroException("Nie można dzielić przez wielomian zerowy.");
        }

        BigRational[] rest = [.. _coefficients];
        int quotientLength = Math.Max(0, Degree - divisor.Degree + 1);
        BigRational[] quotient = new BigRational[quotientLength];
        for (int index = 0; index < quotientLength; index++)
        {
            BigRational factor = rest[index] / divisor.LeadingCoefficient;
            quotient[index] = factor;
            for (int term = 0; term < divisor._coefficients.Length; term++)
            {
                rest[index + term] -= factor * divisor._coefficients[term];
            }
        }

        remainder = FromCoefficients(rest.Skip(quotientLength));
        return FromCoefficients(quotient);
    }

    /// <summary>The difference of two polynomials.</summary>
    /// <param name="left">The minuend.</param>
    /// <param name="right">The subtrahend.</param>
    public static UnivariatePolynomial operator -(UnivariatePolynomial left, UnivariatePolynomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        int length = Math.Max(left._coefficients.Length, right._coefficients.Length);
        BigRational[] result = new BigRational[length];
        for (int power = 0; power < length; power++)
        {
            BigRational a = power < left._coefficients.Length ? left._coefficients[left._coefficients.Length - 1 - power] : BigRational.Zero;
            BigRational b = power < right._coefficients.Length ? right._coefficients[right._coefficients.Length - 1 - power] : BigRational.Zero;
            result[length - 1 - power] = a - b;
        }

        return FromCoefficients(result);
    }

    /// <summary>The product of two polynomials.</summary>
    /// <param name="left">The first factor.</param>
    /// <param name="right">The second factor.</param>
    public static UnivariatePolynomial operator *(UnivariatePolynomial left, UnivariatePolynomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsZero || right.IsZero)
        {
            return Zero;
        }

        BigRational[] result = new BigRational[left._coefficients.Length + right._coefficients.Length - 1];
        for (int i = 0; i < left._coefficients.Length; i++)
        {
            for (int j = 0; j < right._coefficients.Length; j++)
            {
                result[i + j] += left._coefficients[i] * right._coefficients[j];
            }
        }

        return FromCoefficients(result);
    }

    /// <summary>The polynomial with every coefficient multiplied by <paramref name="factor"/>.</summary>
    /// <param name="polynomial">The polynomial.</param>
    /// <param name="factor">The number.</param>
    public static UnivariatePolynomial operator *(UnivariatePolynomial polynomial, BigRational factor)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return FromCoefficients(polynomial._coefficients.Select(c => c * factor));
    }

    /// <summary>The power of the polynomial.</summary>
    /// <param name="exponent">The exponent, at least 0.</param>
    public UnivariatePolynomial Pow(int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        UnivariatePolynomial result = FromCoefficients([BigRational.One]);
        for (int i = 0; i < exponent; i++)
        {
            result *= this;
        }

        return result;
    }

    /// <summary>The monic greatest common divisor of two polynomials (zero when both are zero).</summary>
    /// <param name="a">The first polynomial.</param>
    /// <param name="b">The second polynomial.</param>
    public static UnivariatePolynomial Gcd(UnivariatePolynomial a, UnivariatePolynomial b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        while (!b.IsZero)
        {
            a.DivideWithRemainder(b, out UnivariatePolynomial remainder);
            (a, b) = (b, remainder);
        }

        return a.IsZero ? a : a.Monic();
    }

    /// <summary>The polynomial divided by its leading coefficient.</summary>
    public UnivariatePolynomial Monic() => IsZero ? this : FromCoefficients(_coefficients.Select(c => c / LeadingCoefficient));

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
