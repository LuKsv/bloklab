using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A polynomial in s whose coefficients are numbers or expressions of the parameters (<see cref="ParamValue"/>):
/// <c>Ls + R</c>, <c>s² + ω²</c>. Immutable; the coefficients are kept from the power 0 up, without zeros at the top.
/// </summary>
public sealed class ParamPolynomial : IEquatable<ParamPolynomial>
{
    private readonly ImmutableArray<RationalFunction> _coefficients;

    private ParamPolynomial(IEnumerable<RationalFunction> ascending)
    {
        List<RationalFunction> list = [.. ascending];
        while (list.Count > 0 && list[^1].IsZero)
        {
            list.RemoveAt(list.Count - 1);
        }

        _coefficients = [.. list];
    }

    /// <summary>The zero polynomial.</summary>
    public static ParamPolynomial Zero { get; } = new([]);

    /// <summary>The constant 1.</summary>
    public static ParamPolynomial One { get; } = new([RationalFunction.One]);

    /// <summary>The variable s.</summary>
    public static ParamPolynomial S { get; } = new([RationalFunction.Zero, RationalFunction.One]);

    /// <summary>The degree; −1 for zero.</summary>
    public int Degree => _coefficients.Length - 1;

    /// <summary>True for zero.</summary>
    public bool IsZero => _coefficients.IsEmpty;

    /// <summary>The coefficient of the highest power (zero for the zero polynomial).</summary>
    public RationalFunction Leading => IsZero ? RationalFunction.Zero : _coefficients[^1];

    /// <summary>True when no coefficient has a parameter.</summary>
    public bool IsNumeric => _coefficients.All(ParamValue.IsNumber);

    /// <summary>The coefficient of sᵏ (zero above the degree).</summary>
    public RationalFunction this[int power] => power >= 0 && power < _coefficients.Length ? _coefficients[power] : RationalFunction.Zero;

    /// <summary>From the coefficients of s⁰, s¹, s², ….</summary>
    public static ParamPolynomial FromAscending(IEnumerable<RationalFunction> coefficients)
    {
        ArgumentNullException.ThrowIfNull(coefficients);
        return new ParamPolynomial(coefficients);
    }

    /// <summary>A constant.</summary>
    public static ParamPolynomial Constant(RationalFunction value) => new([value]);

    /// <summary><c>s − p</c>.</summary>
    public static ParamPolynomial Linear(RationalFunction pole) => new([-pole, RationalFunction.One]);

    /// <summary>A polynomial with numeric coefficients.</summary>
    public static ParamPolynomial FromNumeric(UnivariatePolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return new ParamPolynomial(polynomial.Coefficients.Reverse().Select(ParamValue.Of));
    }

    /// <summary>A polynomial in s and the parameters split by the powers of s.</summary>
    public static ParamPolynomial FromPolynomial(Polynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return new ParamPolynomial(polynomial.CoefficientsIn(Symbol.S).Reverse().Select(RationalFunction.FromPolynomial));
    }

    /// <summary>The same polynomial with numeric coefficients; only when <see cref="IsNumeric"/>.</summary>
    public UnivariatePolynomial ToNumeric() =>
        UnivariatePolynomial.FromCoefficients(_coefficients.Reverse().Select(c => ParamValue.AsNumber(c) ?? throw new InvalidOperationException("The polynomial has parameters.")));

    /// <summary>The polynomial as a rational function of s and the parameters.</summary>
    public RationalFunction ToRational()
    {
        RationalFunction result = RationalFunction.Zero;
        RationalFunction power = RationalFunction.One;
        RationalFunction s = RationalFunction.Of(Symbol.S);
        foreach (RationalFunction c in _coefficients)
        {
            result += c * power;
            power *= s;
        }

        return result;
    }

    /// <summary>The coefficients from s⁰ up.</summary>
    public IReadOnlyList<RationalFunction> Ascending => _coefficients;

    /// <summary>Sum.</summary>
    public static ParamPolynomial operator +(ParamPolynomial left, ParamPolynomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        int n = Math.Max(left._coefficients.Length, right._coefficients.Length);
        return new ParamPolynomial(Enumerable.Range(0, n).Select(k => left[k] + right[k]));
    }

    /// <summary>Opposite.</summary>
    public static ParamPolynomial operator -(ParamPolynomial value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new ParamPolynomial(value._coefficients.Select(c => -c));
    }

    /// <summary>Difference.</summary>
    public static ParamPolynomial operator -(ParamPolynomial left, ParamPolynomial right) => left + -right;

    /// <summary>Product.</summary>
    public static ParamPolynomial operator *(ParamPolynomial left, ParamPolynomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsZero || right.IsZero)
        {
            return Zero;
        }

        var result = new RationalFunction[left.Degree + right.Degree + 1];
        Array.Fill(result, RationalFunction.Zero);
        for (int i = 0; i <= left.Degree; i++)
        {
            for (int j = 0; j <= right.Degree; j++)
            {
                result[i + j] += left[i] * right[j];
            }
        }

        return new ParamPolynomial(result);
    }

    /// <summary>Product with a coefficient.</summary>
    public static ParamPolynomial operator *(ParamPolynomial left, RationalFunction factor)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(factor);
        return new ParamPolynomial(left._coefficients.Select(c => c * factor));
    }

    /// <summary>A non-negative power.</summary>
    public ParamPolynomial Pow(int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        ParamPolynomial result = One;
        for (int i = 0; i < exponent; i++)
        {
            result *= this;
        }

        return result;
    }

    /// <summary>The quotient of the division by <paramref name="divisor"/> and the remainder (exact, on rational functions of the parameters).</summary>
    public ParamPolynomial DivideWithRemainder(ParamPolynomial divisor, out ParamPolynomial remainder)
    {
        ArgumentNullException.ThrowIfNull(divisor);
        if (divisor.IsZero)
        {
            throw new DivideByZeroException("Division by the zero polynomial.");
        }

        var rest = new List<RationalFunction>(_coefficients);
        var quotient = new RationalFunction[Math.Max(0, Degree - divisor.Degree + 1)];
        Array.Fill(quotient, RationalFunction.Zero);
        for (int k = Degree - divisor.Degree; k >= 0; k--)
        {
            RationalFunction factor = rest[k + divisor.Degree] / divisor.Leading;
            quotient[k] = factor;
            for (int j = 0; j <= divisor.Degree; j++)
            {
                rest[k + j] -= factor * divisor[j];
            }
        }

        remainder = new ParamPolynomial(rest.Take(Math.Max(0, divisor.Degree)));
        return new ParamPolynomial(quotient);
    }

    /// <summary>The polynomial divided by its leading coefficient.</summary>
    public ParamPolynomial Monic() => IsZero ? this : this * Leading.Inverse();

    /// <summary>The derivative with respect to s.</summary>
    public ParamPolynomial Derivative() => new(_coefficients.Skip(1).Select((c, k) => c * (k + 1)));

    /// <summary>The value at s = <paramref name="point"/>.</summary>
    public RationalFunction Evaluate(RationalFunction point)
    {
        ArgumentNullException.ThrowIfNull(point);
        RationalFunction result = RationalFunction.Zero;
        for (int k = Degree; k >= 0; k--)
        {
            result = (result * point) + _coefficients[k];
        }

        return result;
    }

    /// <inheritdoc/>
    public bool Equals(ParamPolynomial? other) => other is not null && _coefficients.SequenceEqual(other._coefficients);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as ParamPolynomial);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (RationalFunction c in _coefficients)
        {
            hash.Add(c);
        }

        return hash.ToHashCode();
    }

    /// <summary>Equality of the coefficients.</summary>
    public static bool operator ==(ParamPolynomial? left, ParamPolynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Inequality of the coefficients.</summary>
    public static bool operator !=(ParamPolynomial? left, ParamPolynomial? right) => !(left == right);

    /// <inheritdoc/>
    public override string ToString() => ToRational().ToString();
}
