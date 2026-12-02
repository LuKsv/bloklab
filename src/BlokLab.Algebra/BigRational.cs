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

    /// <summary>
    /// Parses "3", "-2/5", "0.25", "0,5" (decimal comma), "−3/9" (Unicode minus), "+1.5/0.5".
    /// Grammar: optional sign (<c>+</c>, <c>-</c>, <c>−</c>), a decimal number, optionally <c>/</c> and a decimal number;
    /// a decimal number is ASCII digits with an optional <c>.</c> or <c>,</c> between digits.
    /// Whitespace is allowed around the whole text and around <c>/</c>.
    /// </summary>
    /// <exception cref="FormatException">The text is not a number in this form, or the denominator is zero.</exception>
    public static BigRational Parse(string text) =>
        TryParse(text, out BigRational value) ? value : throw new FormatException($"'{text}' is not a valid number.");

    /// <summary>Like <see cref="Parse"/>, but returns false instead of throwing.</summary>
    public static bool TryParse(string? text, out BigRational value)
    {
        value = Zero;
        if (text is null)
        {
            return false;
        }

        ReadOnlySpan<char> span = text.AsSpan().Trim();
        bool negative = false;
        if (!span.IsEmpty && span[0] is '+' or '-' or '−')
        {
            negative = span[0] != '+';
            span = span[1..];
        }

        int slash = span.IndexOf('/');
        ReadOnlySpan<char> numeratorText = slash < 0 ? span : span[..slash].TrimEnd();
        ReadOnlySpan<char> denominatorText = slash < 0 ? "1" : span[(slash + 1)..].TrimStart();

        if (!TryParseDecimal(numeratorText, out BigRational numerator)
            || !TryParseDecimal(denominatorText, out BigRational denominator)
            || denominator.IsZero)
        {
            return false;
        }

        value = numerator / denominator;
        if (negative)
        {
            value = -value;
        }

        return true;
    }

    // Digits, optionally followed by '.' or ',' and more digits (ASCII only, no sign, no whitespace).
    private static bool TryParseDecimal(ReadOnlySpan<char> text, out BigRational value)
    {
        value = Zero;
        int separator = text.IndexOfAny('.', ',');
        ReadOnlySpan<char> integerPart = separator < 0 ? text : text[..separator];
        ReadOnlySpan<char> fractionPart = separator < 0 ? [] : text[(separator + 1)..];

        if (!IsAsciiDigits(integerPart) || (separator >= 0 && !IsAsciiDigits(fractionPart)))
        {
            return false;
        }

        BigInteger digits = BigInteger.Parse(string.Concat(integerPart, fractionPart), NumberStyles.None, CultureInfo.InvariantCulture);
        value = new BigRational(digits, BigInteger.Pow(10, fractionPart.Length));
        return true;
    }

    private static bool IsAsciiDigits(ReadOnlySpan<char> text) =>
        !text.IsEmpty && !text.ContainsAnyExceptInRange('0', '9');

    /// <summary>
    /// Nearest <see cref="double"/> (correctly rounded in the normal range), also when the numerator and
    /// denominator are far outside the <see cref="double"/> range; values beyond it give ±infinity or 0.
    /// For display and numerical work only (milestone M6); exact computations never use it.
    /// </summary>
    public double ToDouble()
    {
        if (IsZero)
        {
            return 0.0;
        }

        // Scale so that the integer quotient has about 64 significant bits, then undo the scaling exactly.
        BigInteger numerator = BigInteger.Abs(Numerator);
        BigInteger denominator = Denominator;
        long shift = 64 - (numerator.GetBitLength() - denominator.GetBitLength());
        if (shift > 0)
        {
            numerator <<= (int)shift;
        }
        else
        {
            denominator <<= (int)-shift;
        }

        // Sticky bit: a non-zero remainder sets the lowest bit, so an exact tie stays distinguishable below.
        BigInteger quotient = BigInteger.DivRem(numerator, denominator, out BigInteger remainder);
        if (!remainder.IsZero)
        {
            quotient |= BigInteger.One;
        }

        // Round to 53 significant bits (to nearest, ties to even) ourselves: the BigInteger to double
        // conversion truncates. A value below 2^54 converts to double exactly.
        int excess = (int)quotient.GetBitLength() - 53;
        BigInteger mantissa = quotient >> excess;
        BigInteger dropped = quotient - (mantissa << excess);
        BigInteger half = BigInteger.One << (excess - 1);
        if (dropped > half || (dropped == half && !mantissa.IsEven))
        {
            mantissa += BigInteger.One;
        }

        long exponent = excess - shift;
        double magnitude = Math.ScaleB((double)mantissa, (int)Math.Clamp(exponent, int.MinValue, int.MaxValue));
        return Numerator.Sign < 0 ? -magnitude : magnitude;
    }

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
