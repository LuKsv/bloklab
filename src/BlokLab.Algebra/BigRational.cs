using System.Globalization;
using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// Exact rational number with <see cref="BigInteger"/> numerator and denominator.
/// Always reduced, the denominator is always positive and zero is 0/1.
/// <c>default(BigRational)</c> equals <see cref="Zero"/>.
/// </summary>
public readonly struct BigRational : IEquatable<BigRational>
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
