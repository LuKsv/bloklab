using System.Globalization;
using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// Exact rational number with <see cref="BigInteger"/> numerator and denominator.
/// Always reduced, the denominator is always positive and zero is 0/1.
/// <c>default(BigRational)</c> equals <see cref="Zero"/>.
/// </summary>
public readonly struct BigRational : IEquatable<BigRational>, IComparable<BigRational>
{
    // Zero only in default(BigRational); always read through Denominator, which maps it to 1.
    private readonly BigInteger _denominator;

    /// <summary>Creates the integer <paramref name="value"/>.</summary>
    public BigRational(BigInteger value)
    {
        Numerator = value;
        _denominator = BigInteger.One;
    }

    /// <summary>Creates <paramref name="numerator"/>/<paramref name="denominator"/> in lowest terms.</summary>
    /// <exception cref="ArgumentException">The denominator is zero.</exception>
    public BigRational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
        {
            throw new ArgumentException("The denominator must not be zero.", nameof(denominator));
        }

        if (numerator.IsZero)
        {
            Numerator = BigInteger.Zero;
            _denominator = BigInteger.One;
            return;
        }

        if (denominator.Sign < 0)
        {
            numerator = -numerator;
            denominator = -denominator;
        }

        BigInteger gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        Numerator = numerator / gcd;
        _denominator = denominator / gcd;
    }

    // Trusted path: the caller guarantees lowest terms and a positive denominator.
    private BigRational(BigInteger numerator, BigInteger denominator, bool alreadyReduced)
    {
        _ = alreadyReduced;
        Numerator = numerator;
        _denominator = denominator;
    }

    /// <summary>The number 0.</summary>
    public static BigRational Zero => default;

    /// <summary>The number 1.</summary>
    public static BigRational One { get; } = new(BigInteger.One);

    /// <summary>Numerator in lowest terms; carries the sign.</summary>
    public BigInteger Numerator { get; }

    /// <summary>Denominator in lowest terms; always positive.</summary>
    public BigInteger Denominator => _denominator.IsZero ? BigInteger.One : _denominator;

    /// <summary>True for 0.</summary>
    public bool IsZero => Numerator.IsZero;

    /// <summary>True when the denominator is 1.</summary>
    public bool IsInteger => Denominator.IsOne;

    /// <summary>-1, 0 or 1.</summary>
    public int Sign => Numerator.Sign;

    /// <summary>Absolute value.</summary>
    public BigRational Abs() => Numerator.Sign < 0 ? -this : this;

    /// <summary>1 / this.</summary>
    /// <exception cref="DivideByZeroException">The value is zero.</exception>
    public BigRational Inverse()
    {
        if (IsZero)
        {
            throw new DivideByZeroException("Zero has no inverse.");
        }

        return Numerator.Sign > 0
            ? new BigRational(Denominator, Numerator, alreadyReduced: true)
            : new BigRational(-Denominator, -Numerator, alreadyReduced: true);
    }

    /// <summary>this^<paramref name="exponent"/>; a negative exponent inverts first. x^0 = 1 (also 0^0).</summary>
    /// <exception cref="DivideByZeroException">Zero raised to a negative exponent.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is <see cref="int.MinValue"/>.</exception>
    public BigRational Pow(int exponent)
    {
        if (exponent == int.MinValue)
        {
            throw new ArgumentOutOfRangeException(nameof(exponent), "The exponent is out of range.");
        }

        if (exponent < 0)
        {
            return Inverse().Pow(-exponent);
        }

        // Powers of coprime integers stay coprime, so the result is already reduced.
        return new BigRational(BigInteger.Pow(Numerator, exponent), BigInteger.Pow(Denominator, exponent), alreadyReduced: true);
    }

    /// <summary>Negation.</summary>
    public static BigRational operator -(BigRational value) =>
        new(-value.Numerator, value.Denominator, alreadyReduced: true);

    /// <summary>Exact sum.</summary>
    public static BigRational operator +(BigRational left, BigRational right) =>
        left.Denominator == right.Denominator
            ? new BigRational(left.Numerator + right.Numerator, left.Denominator)
            : new BigRational(
                (left.Numerator * right.Denominator) + (right.Numerator * left.Denominator),
                left.Denominator * right.Denominator);

    /// <summary>Exact difference.</summary>
    public static BigRational operator -(BigRational left, BigRational right) => left + -right;

    /// <summary>Exact product.</summary>
    public static BigRational operator *(BigRational left, BigRational right) =>
        new(left.Numerator * right.Numerator, left.Denominator * right.Denominator);

    /// <summary>Exact quotient.</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    public static BigRational operator /(BigRational left, BigRational right)
    {
        if (right.IsZero)
        {
            throw new DivideByZeroException("Division by zero.");
        }

        return new BigRational(left.Numerator * right.Denominator, left.Denominator * right.Numerator);
    }

    /// <summary>Less than.</summary>
    public static bool operator <(BigRational left, BigRational right) => left.CompareTo(right) < 0;

    /// <summary>Greater than.</summary>
    public static bool operator >(BigRational left, BigRational right) => left.CompareTo(right) > 0;

    /// <summary>Less than or equal.</summary>
    public static bool operator <=(BigRational left, BigRational right) => left.CompareTo(right) <= 0;

    /// <summary>Greater than or equal.</summary>
    public static bool operator >=(BigRational left, BigRational right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public int CompareTo(BigRational other) =>
        Denominator == other.Denominator
            ? Numerator.CompareTo(other.Numerator)
            : (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);

    /// <summary>Converts an <see cref="int"/> exactly.</summary>
    public static implicit operator BigRational(int value) => new(value);

    /// <summary>Converts a <see cref="long"/> exactly.</summary>
    public static implicit operator BigRational(long value) => new(value);

    /// <summary>Converts a <see cref="BigInteger"/> exactly.</summary>
    public static implicit operator BigRational(BigInteger value) => new(value);

    /// <summary>Value equality (both values are always in lowest terms).</summary>
    public static bool operator ==(BigRational left, BigRational right) => left.Equals(right);

    /// <summary>Value inequality.</summary>
    public static bool operator !=(BigRational left, BigRational right) => !left.Equals(right);

    /// <inheritdoc />
    public bool Equals(BigRational other) => Numerator == other.Numerator && Denominator == other.Denominator;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is BigRational other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    /// <summary>Culture-independent text: "3", "-2/5".</summary>
    public override string ToString()
    {
        string numerator = Numerator.ToString(CultureInfo.InvariantCulture);
        return IsInteger ? numerator : numerator + "/" + Denominator.ToString(CultureInfo.InvariantCulture);
    }
}
