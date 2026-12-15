using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// An exact complex number re + im·j whose parts are <see cref="QuadraticSurd"/> (LAL-002), e.g. the pole −1 + √2/2·j.
/// All operations are exact. Both parts must be combinable in <see cref="QuadraticSurd"/> terms: two irrational parts
/// with different radicands cannot be multiplied or added (an <see cref="InvalidOperationException"/> names them).
/// Only the argument is numeric, and it is named so (<see cref="ApproximateArgument"/>).
/// <c>default(ExactComplex)</c> is 0.
/// </summary>
public readonly struct ExactComplex : IEquatable<ExactComplex>
{
    /// <summary>Creates <paramref name="real"/> + <paramref name="imaginary"/>·j.</summary>
    public ExactComplex(QuadraticSurd real, QuadraticSurd imaginary)
    {
        Real = real;
        Imaginary = imaginary;
    }

    /// <summary>The number 0.</summary>
    public static ExactComplex Zero => default;

    /// <summary>The number 1.</summary>
    public static ExactComplex One { get; } = new(QuadraticSurd.One, QuadraticSurd.Zero);

    /// <summary>The imaginary unit j.</summary>
    public static ExactComplex J { get; } = new(QuadraticSurd.Zero, QuadraticSurd.One);

    /// <summary>The real part.</summary>
    public QuadraticSurd Real { get; }

    /// <summary>The imaginary part (the coefficient of j).</summary>
    public QuadraticSurd Imaginary { get; }

    /// <summary>True when the imaginary part is zero.</summary>
    public bool IsReal => Imaginary.IsZero;

    /// <summary>True for 0.</summary>
    public bool IsZero => Real.IsZero && Imaginary.IsZero;

    /// <summary>The modulus squared re² + im², exact (the modulus itself is a square root of it).</summary>
    public QuadraticSurd ModulusSquared => (Real * Real) + (Imaginary * Imaginary);

    /// <summary>The argument in radians, <b>approximate</b>: it is not an exact quantity. Zero has argument 0.</summary>
    public double ApproximateArgument => IsZero ? 0 : Math.Atan2(Imaginary.ToDouble(), Real.ToDouble());

    /// <summary>The nearest numeric complex number (approximate), for plots and checks.</summary>
    public Complex ToApproximate() => new(Real.ToDouble(), Imaginary.ToDouble());

    /// <summary>The conjugate re − im·j.</summary>
    public ExactComplex Conjugate() => new(Real, -Imaginary);

    /// <summary>The reciprocal 1/z = z̄/|z|².</summary>
    /// <exception cref="DivideByZeroException">The number is zero.</exception>
    public ExactComplex Inverse()
    {
        if (IsZero)
        {
            throw new DivideByZeroException("The reciprocal of zero does not exist.");
        }

        QuadraticSurd norm = ModulusSquared;
        return new ExactComplex(Real / norm, -Imaginary / norm);
    }

    /// <summary>The integer power; a negative exponent gives the power of the reciprocal.</summary>
    /// <exception cref="DivideByZeroException">Zero to a negative power.</exception>
    public ExactComplex Pow(int exponent)
    {
        if (exponent < 0)
        {
            return Inverse().Pow(checked(-exponent));
        }

        ExactComplex result = One;
        ExactComplex factor = this;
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

    /// <summary>A real number as a complex number.</summary>
    public static implicit operator ExactComplex(QuadraticSurd value) => new(value, QuadraticSurd.Zero);

    /// <summary>A rational number as a complex number.</summary>
    public static implicit operator ExactComplex(BigRational value) => new(new QuadraticSurd(value), QuadraticSurd.Zero);

    /// <summary>An integer as a complex number.</summary>
    public static implicit operator ExactComplex(int value) => new(value, QuadraticSurd.Zero);

    /// <summary>The sign-changed number.</summary>
    public static ExactComplex operator -(ExactComplex value) => new(-value.Real, -value.Imaginary);

    /// <summary>The sum.</summary>
    public static ExactComplex operator +(ExactComplex left, ExactComplex right) =>
        new(left.Real + right.Real, left.Imaginary + right.Imaginary);

    /// <summary>The difference.</summary>
    public static ExactComplex operator -(ExactComplex left, ExactComplex right) =>
        new(left.Real - right.Real, left.Imaginary - right.Imaginary);

    /// <summary>The product (a + bj)(c + dj) = (ac − bd) + (ad + bc)j.</summary>
    public static ExactComplex operator *(ExactComplex left, ExactComplex right) =>
        new(
            (left.Real * right.Real) - (left.Imaginary * right.Imaginary),
            (left.Real * right.Imaginary) + (left.Imaginary * right.Real));

    /// <summary>The quotient, by multiplying with the conjugate of the divisor.</summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    public static ExactComplex operator /(ExactComplex left, ExactComplex right) => left * right.Inverse();

    /// <summary>Structural (= mathematical) equality.</summary>
    public static bool operator ==(ExactComplex left, ExactComplex right) => left.Equals(right);

    /// <summary>Structural (= mathematical) inequality.</summary>
    public static bool operator !=(ExactComplex left, ExactComplex right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(ExactComplex other) => Real.Equals(other.Real) && Imaginary.Equals(other.Imaginary);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ExactComplex other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Real, Imaginary);

    /// <summary>Plain text such as <c>-2 + 3j</c>.</summary>
    public override string ToString()
    {
        if (IsReal)
        {
            return Real.ToString();
        }

        string imaginary = Imaginary.IsRational
            ? (Imaginary.Rational == BigRational.One ? "j" : Imaginary.Rational == -BigRational.One ? "-j" : Imaginary + "j")
            : "(" + Imaginary + ")j";
        if (Real.IsZero)
        {
            return imaginary;
        }

        return imaginary.StartsWith('-') ? $"{Real} - {imaginary[1..]}" : $"{Real} + {imaginary}";
    }
}
