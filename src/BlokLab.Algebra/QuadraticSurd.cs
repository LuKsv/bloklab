using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// An exact number a + b·√d with rational a and b and a square-free integer d ≥ 2 (LAL-001). A number with b = 0 is
/// rational and has d = 1, so every value has exactly one representation and structural equality is mathematical equality.
/// Numbers with different radicands d (both irrational) cannot be combined: the operation throws an
/// <see cref="InvalidOperationException"/> that names both radicands. <c>default(QuadraticSurd)</c> is 0.
/// </summary>
public readonly struct QuadraticSurd : IEquatable<QuadraticSurd>, IComparable<QuadraticSurd>
{
    // Beyond this the square part of a radicand is not searched for (trial division would take too long).
    private static readonly BigInteger FactoringLimit = BigInteger.Pow(10, 12);

    private readonly BigInteger _radicand;

    private QuadraticSurd(BigRational rational, BigRational irrational, BigInteger radicand)
    {
        Rational = rational;
        if (irrational.IsZero)
        {
            Irrational = BigRational.Zero;
            _radicand = BigInteger.One;
        }
        else
        {
            Irrational = irrational;
            _radicand = radicand;
        }
    }

    /// <summary>The number 0.</summary>
    public static QuadraticSurd Zero => default;

    /// <summary>The number 1.</summary>
    public static QuadraticSurd One { get; } = new(BigRational.One);

    /// <summary>Creates the rational number <paramref name="value"/>.</summary>
    public QuadraticSurd(BigRational value)
    {
        Rational = value;
        Irrational = BigRational.Zero;
        _radicand = BigInteger.One;
    }

    /// <summary>The rational part a of a + b√d.</summary>
    public BigRational Rational { get; }

    /// <summary>The coefficient b of √d (zero for a rational number).</summary>
    public BigRational Irrational { get; }

    /// <summary>The square-free radicand d (1 for a rational number).</summary>
    public BigInteger Radicand => _radicand.IsZero ? BigInteger.One : _radicand;

    /// <summary>True when the number has no √ part.</summary>
    public bool IsRational => Irrational.IsZero;

    /// <summary>True for 0.</summary>
    public bool IsZero => Rational.IsZero && Irrational.IsZero;

    /// <summary>The sign of the number, decided exactly: −1, 0 or 1.</summary>
    public int Sign
    {
        get
        {
            if (Irrational.IsZero)
            {
                return Rational.Sign;
            }

            if (Rational.IsZero || Rational.Sign == Irrational.Sign)
            {
                return Irrational.Sign;
            }

            // Opposite signs: compare a² with b²·d (never equal, because d is square-free and b ≠ 0).
            return Rational * Rational > Irrational * Irrational * new BigRational(Radicand) ? Rational.Sign : Irrational.Sign;
        }
    }

    /// <summary>Creates a + b·√d; <paramref name="radicand"/> must be square-free and at least 2.</summary>
    /// <exception cref="ArgumentException">The radicand is below 2 or has a square factor (use <see cref="Sqrt"/> to simplify).</exception>
    public static QuadraticSurd Create(BigRational rational, BigRational irrational, BigInteger radicand)
    {
        if (irrational.IsZero)
        {
            return new QuadraticSurd(rational);
        }

        if (radicand < 2 || !IsSquareFree(radicand))
        {
            throw new ArgumentException($"The radicand {radicand} must be a square-free integer of at least 2.", nameof(radicand));
        }

        return new QuadraticSurd(rational, irrational, radicand);
    }

    /// <summary>The square root of a non-negative rational number, simplified: √(k²·m) = k√m, √(n/m) = √(nm)/m.</summary>
    /// <exception cref="ArgumentException">The value is negative, or its radicand is too large to simplify.</exception>
    public static QuadraticSurd Sqrt(BigRational value)
    {
        if (value.Sign < 0)
        {
            throw new ArgumentException("The square root of a negative number is not a real number.", nameof(value));
        }

        if (value.IsZero)
        {
            return Zero;
        }

        // √(n/m) = √(n·m) / m
        BigInteger product = value.Numerator * value.Denominator;
        (BigInteger outside, BigInteger inside) = SplitSquare(product);
        return inside.IsOne
            ? new QuadraticSurd(new BigRational(outside, value.Denominator))
            : new QuadraticSurd(BigRational.Zero, new BigRational(outside, value.Denominator), inside);
    }

    /// <summary>The nearest <see cref="double"/>; for display of plots and checks only, never for decisions.</summary>
    public double ToDouble() => Rational.ToDouble() + (Irrational.IsZero ? 0 : Irrational.ToDouble() * Math.Sqrt((double)Radicand));

    /// <summary>The conjugate a − b√d.</summary>
    public QuadraticSurd Conjugate() => new(Rational, -Irrational, Radicand);

    /// <summary>The reciprocal 1/x.</summary>
    /// <exception cref="DivideByZeroException">The number is zero.</exception>
    public QuadraticSurd Inverse()
    {
        if (IsZero)
        {
            throw new DivideByZeroException("The reciprocal of zero does not exist.");
        }

        if (IsRational)
        {
            return new QuadraticSurd(Rational.Inverse());
        }

        // 1/(a + b√d) = (a − b√d)/(a² − b²d)
        BigRational norm = Rational * Rational - (Irrational * Irrational * new BigRational(Radicand));
        return new QuadraticSurd(Rational / norm, -Irrational / norm, Radicand);
    }

    /// <summary>The integer power; a negative exponent gives the power of the reciprocal.</summary>
    /// <exception cref="DivideByZeroException">Zero to a negative power.</exception>
    public QuadraticSurd Pow(int exponent)
    {
        if (exponent < 0)
        {
            return Inverse().Pow(checked(-exponent));
        }

        QuadraticSurd result = One;
        QuadraticSurd factor = this;
        for (int n = exponent; n > 0; n >>= 1)
        {
            if ((n & 1) == 1)
            {
                result *= factor;
            }

            if (n > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }

    /// <summary>The sign-changed number.</summary>
    public static QuadraticSurd operator -(QuadraticSurd value) => new(-value.Rational, -value.Irrational, value.Radicand);

    /// <summary>The sum.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    public static QuadraticSurd operator +(QuadraticSurd left, QuadraticSurd right) =>
        new(left.Rational + right.Rational, left.Irrational + right.Irrational, CommonRadicand(left, right));

    /// <summary>The difference.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    public static QuadraticSurd operator -(QuadraticSurd left, QuadraticSurd right) => left + -right;

    /// <summary>The product.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    public static QuadraticSurd operator *(QuadraticSurd left, QuadraticSurd right)
    {
        BigInteger d = CommonRadicand(left, right);
        BigRational dd = new(d);
        return new QuadraticSurd(
            (left.Rational * right.Rational) + (left.Irrational * right.Irrational * dd),
            (left.Rational * right.Irrational) + (left.Irrational * right.Rational),
            d);
    }

    /// <summary>The quotient (by multiplying with the conjugate of the divisor).</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    public static QuadraticSurd operator /(QuadraticSurd left, QuadraticSurd right)
    {
        _ = CommonRadicand(left, right);
        return left * right.Inverse();
    }

    /// <summary>A rational number as a number with a root.</summary>
    public static implicit operator QuadraticSurd(BigRational value) => new(value);

    /// <summary>An integer as a number with a root.</summary>
    public static implicit operator QuadraticSurd(int value) => new(new BigRational(value));

    /// <summary>Whether <paramref name="left"/> is less than <paramref name="right"/> (exact).</summary>
    public static bool operator <(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) < 0;

    /// <summary>Whether <paramref name="left"/> is greater than <paramref name="right"/> (exact).</summary>
    public static bool operator >(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) > 0;

    /// <summary>Whether <paramref name="left"/> is at most <paramref name="right"/> (exact).</summary>
    public static bool operator <=(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) <= 0;

    /// <summary>Whether <paramref name="left"/> is at least <paramref name="right"/> (exact).</summary>
    public static bool operator >=(QuadraticSurd left, QuadraticSurd right) => left.CompareTo(right) >= 0;

    /// <summary>Structural (= mathematical) equality.</summary>
    public static bool operator ==(QuadraticSurd left, QuadraticSurd right) => left.Equals(right);

    /// <summary>Structural (= mathematical) inequality.</summary>
    public static bool operator !=(QuadraticSurd left, QuadraticSurd right) => !left.Equals(right);

    /// <summary>Compares exactly, through the sign of the difference.</summary>
    /// <exception cref="InvalidOperationException">Different radicands.</exception>
    public int CompareTo(QuadraticSurd other) => (this - other).Sign;

    /// <inheritdoc/>
    public bool Equals(QuadraticSurd other) =>
        Rational.Equals(other.Rational) && Irrational.Equals(other.Irrational) && Radicand == other.Radicand;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is QuadraticSurd other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Rational, Irrational, Radicand);

    /// <summary>Plain text such as <c>1/2 + 3√5</c> (the formula forms are made by the display code).</summary>
    public override string ToString()
    {
        if (IsRational)
        {
            return Rational.ToString();
        }

        string root = (Irrational == BigRational.One ? "" : Irrational == -BigRational.One ? "-" : Irrational.ToString()) + "√" + Radicand;
        return Rational.IsZero ? root : $"{Rational} {(Irrational.Sign < 0 ? "-" : "+")} {root.TrimStart('-')}";
    }

    private static BigInteger CommonRadicand(QuadraticSurd left, QuadraticSurd right)
    {
        if (left.IsRational)
        {
            return right.Radicand;
        }

        if (right.IsRational || left.Radicand == right.Radicand)
        {
            return left.Radicand;
        }

        throw new InvalidOperationException(
            $"Numbers with √{left.Radicand} and √{right.Radicand} cannot be combined: the radicands must be equal.");
    }

    private static bool IsSquareFree(BigInteger n) => SplitSquare(n).Outside.IsOne;

    // n = outside² · inside with inside square-free (trial division).
    private static (BigInteger Outside, BigInteger Inside) SplitSquare(BigInteger n)
    {
        if (n > FactoringLimit)
        {
            throw new ArgumentException($"The number {n} is too large to find its square factor.", nameof(n));
        }

        BigInteger outside = BigInteger.One;
        BigInteger inside = BigInteger.One;
        BigInteger rest = n;
        for (BigInteger p = 2; p * p <= rest; p += p.IsEven ? 1 : 2)
        {
            int exponent = 0;
            while ((rest % p).IsZero)
            {
                rest /= p;
                exponent++;
            }

            outside *= BigInteger.Pow(p, exponent / 2);
            if (exponent % 2 == 1)
            {
                inside *= p;
            }
        }

        return (outside, inside * rest);
    }
}
