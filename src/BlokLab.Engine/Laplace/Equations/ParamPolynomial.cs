// Kolekcje niezmienne; potem przestrzenie nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A polynomial in s whose coefficients are numbers or expressions of the parameters (<see cref="ParamValue"/>):
/// <c>Ls + R</c>, <c>s² + ω²</c>. Immutable; the coefficients are kept from the power 0 up, without zeros at the top.
/// </summary>
// Wielomian zmiennej s o współczynnikach z parametrami.
public sealed class ParamPolynomial : IEquatable<ParamPolynomial>
{
    // Współczynniki rosnąco.
    private readonly ImmutableArray<RationalFunction> _coefficients;

    // Konstruktor: obcina zera z góry.
    private ParamPolynomial(IEnumerable<RationalFunction> ascending)
    {
        // Lista.
        List<RationalFunction> list = [.. ascending];
        // Zera na końcu…
        while (list.Count > 0 && list[^1].IsZero)
        {
            // …usuwamy.
            list.RemoveAt(list.Count - 1);
        }

        // Zapamiętujemy.
        _coefficients = [.. list];
    }

    /// <summary>The zero polynomial.</summary>
    // Zero.
    public static ParamPolynomial Zero { get; } = new([]);

    /// <summary>The constant 1.</summary>
    // Jedynka.
    public static ParamPolynomial One { get; } = new([RationalFunction.One]);

    /// <summary>The variable s.</summary>
    // s.
    public static ParamPolynomial S { get; } = new([RationalFunction.Zero, RationalFunction.One]);

    /// <summary>The degree; −1 for zero.</summary>
    // Stopień.
    public int Degree => _coefficients.Length - 1;

    /// <summary>True for zero.</summary>
    // Czy zero.
    public bool IsZero => _coefficients.IsEmpty;

    /// <summary>The coefficient of the highest power (zero for the zero polynomial).</summary>
    // Współczynnik wiodący.
    public RationalFunction Leading => IsZero ? RationalFunction.Zero : _coefficients[^1];

    /// <summary>True when no coefficient has a parameter.</summary>
    // Czy same liczby.
    public bool IsNumeric => _coefficients.All(ParamValue.IsNumber);

    /// <summary>The coefficient of sᵏ (zero above the degree).</summary>
    // Współczynnik przy sⁿ.
    public RationalFunction this[int power] => power >= 0 && power < _coefficients.Length ? _coefficients[power] : RationalFunction.Zero;

    /// <summary>From the coefficients of s⁰, s¹, s², ….</summary>
    // Z listy rosnąco.
    public static ParamPolynomial FromAscending(IEnumerable<RationalFunction> coefficients)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(coefficients);
        // Wielomian.
        return new ParamPolynomial(coefficients);
    }

    /// <summary>A constant.</summary>
    // Stała.
    public static ParamPolynomial Constant(RationalFunction value) => new([value]);

    /// <summary><c>s − p</c>.</summary>
    // s − p.
    public static ParamPolynomial Linear(RationalFunction pole) => new([-pole, RationalFunction.One]);

    /// <summary>A polynomial with numeric coefficients.</summary>
    // Z wielomianu liczbowego.
    public static ParamPolynomial FromNumeric(UnivariatePolynomial polynomial)
    {
        // Nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian.
        return new ParamPolynomial(polynomial.Coefficients.Reverse().Select(ParamValue.Of));
    }

    /// <summary>A polynomial in s and the parameters split by the powers of s.</summary>
    // Z wielomianu algebry (zmienna s).
    public static ParamPolynomial FromPolynomial(Polynomial polynomial)
    {
        // Nie może być null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian.
        return new ParamPolynomial(polynomial.CoefficientsIn(Symbol.S).Reverse().Select(RationalFunction.FromPolynomial));
    }

    /// <summary>The same polynomial with numeric coefficients; only when <see cref="IsNumeric"/>.</summary>
    // Na wielomian liczbowy.
    public UnivariatePolynomial ToNumeric() =>
        UnivariatePolynomial.FromCoefficients(_coefficients.Reverse().Select(c => ParamValue.AsNumber(c) ?? throw new InvalidOperationException("The polynomial has parameters.")));

    /// <summary>The polynomial as a rational function of s and the parameters.</summary>
    // Na funkcję wymierną.
    public RationalFunction ToRational()
    {
        // Wynik.
        RationalFunction result = RationalFunction.Zero;
        // Potęga s.
        RationalFunction power = RationalFunction.One;
        // s.
        RationalFunction s = RationalFunction.Of(Symbol.S);
        // Dla każdego współczynnika…
        foreach (RationalFunction c in _coefficients)
        {
            // …dodajemy…
            result += c * power;
            // …następna potęga.
            power *= s;
        }

        // Wynik.
        return result;
    }

    /// <summary>The coefficients from s⁰ up.</summary>
    // Współczynniki rosnąco.
    public IReadOnlyList<RationalFunction> Ascending => _coefficients;

    /// <summary>Sum.</summary>
    // Suma.
    public static ParamPolynomial operator +(ParamPolynomial left, ParamPolynomial right)
    {
        // Lewy nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie null.
        ArgumentNullException.ThrowIfNull(right);
        // Dłuższy.
        int n = Math.Max(left._coefficients.Length, right._coefficients.Length);
        // Wynik.
        return new ParamPolynomial(Enumerable.Range(0, n).Select(k => left[k] + right[k]));
    }

    /// <summary>Opposite.</summary>
    // Przeciwny.
    public static ParamPolynomial operator -(ParamPolynomial value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Wynik.
        return new ParamPolynomial(value._coefficients.Select(c => -c));
    }

    /// <summary>Difference.</summary>
    // Różnica.
    public static ParamPolynomial operator -(ParamPolynomial left, ParamPolynomial right) => left + -right;

    /// <summary>Product.</summary>
    // Iloczyn.
    public static ParamPolynomial operator *(ParamPolynomial left, ParamPolynomial right)
    {
        // Lewy nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie null.
        ArgumentNullException.ThrowIfNull(right);
        // Zero…
        if (left.IsZero || right.IsZero)
        {
            // …zero.
            return Zero;
        }

        // Wynik…
        var result = new RationalFunction[left.Degree + right.Degree + 1];
        // …zera.
        Array.Fill(result, RationalFunction.Zero);
        // Każdy z każdym…
        for (int i = 0; i <= left.Degree; i++)
        {
            // …współczynnikiem…
            for (int j = 0; j <= right.Degree; j++)
            {
                // …iloczyn.
                result[i + j] += left[i] * right[j];
            }
        }

        // Wynik.
        return new ParamPolynomial(result);
    }

    /// <summary>Product with a coefficient.</summary>
    // Razy stała.
    public static ParamPolynomial operator *(ParamPolynomial left, RationalFunction factor)
    {
        // Wielomian nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Czynnik nie null.
        ArgumentNullException.ThrowIfNull(factor);
        // Wynik.
        return new ParamPolynomial(left._coefficients.Select(c => c * factor));
    }

    /// <summary>A non-negative power.</summary>
    // Potęga.
    public ParamPolynomial Pow(int exponent)
    {
        // Wykładnik nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        // Wynik.
        ParamPolynomial result = One;
        // Mnożymy…
        for (int i = 0; i < exponent; i++)
        {
            // …raz po razie.
            result *= this;
        }

        // Wynik.
        return result;
    }

    /// <summary>The quotient of the division by <paramref name="divisor"/> and the remainder (exact, on rational functions of the parameters).</summary>
    // Dzielenie z resztą.
    public ParamPolynomial DivideWithRemainder(ParamPolynomial divisor, out ParamPolynomial remainder)
    {
        // Dzielnik nie null.
        ArgumentNullException.ThrowIfNull(divisor);
        // Zero…
        if (divisor.IsZero)
        {
            // …błąd.
            throw new DivideByZeroException("Division by the zero polynomial.");
        }

        // Reszta robocza.
        var rest = new List<RationalFunction>(_coefficients);
        // Iloraz…
        var quotient = new RationalFunction[Math.Max(0, Degree - divisor.Degree + 1)];
        // …zera.
        Array.Fill(quotient, RationalFunction.Zero);
        // Od najwyższej potęgi…
        for (int k = Degree - divisor.Degree; k >= 0; k--)
        {
            // …współczynnik…
            RationalFunction factor = rest[k + divisor.Degree] / divisor.Leading;
            // …do ilorazu…
            quotient[k] = factor;
            // …odejmujemy…
            for (int j = 0; j <= divisor.Degree; j++)
            {
                // …dzielnik razy współczynnik.
                rest[k + j] -= factor * divisor[j];
            }
        }

        // Reszta.
        remainder = new ParamPolynomial(rest.Take(Math.Max(0, divisor.Degree)));
        // Iloraz.
        return new ParamPolynomial(quotient);
    }

    /// <summary>The polynomial divided by its leading coefficient.</summary>
    // Unormowany.
    public ParamPolynomial Monic() => IsZero ? this : this * Leading.Inverse();

    /// <summary>The derivative with respect to s.</summary>
    // Pochodna.
    public ParamPolynomial Derivative() => new(_coefficients.Skip(1).Select((c, k) => c * (k + 1)));

    /// <summary>The value at s = <paramref name="point"/>.</summary>
    // Wartość w punkcie (schemat Hornera).
    public RationalFunction Evaluate(RationalFunction point)
    {
        // Punkt nie null.
        ArgumentNullException.ThrowIfNull(point);
        // Wynik.
        RationalFunction result = RationalFunction.Zero;
        // Od najwyższej…
        for (int k = Degree; k >= 0; k--)
        {
            // …Horner.
            result = (result * point) + _coefficients[k];
        }

        // Wynik.
        return result;
    }

    /// <inheritdoc/>
    // Równość.
    public bool Equals(ParamPolynomial? other) => other is not null && _coefficients.SequenceEqual(other._coefficients);

    /// <inheritdoc/>
    // Równość z obiektem.
    public override bool Equals(object? obj) => Equals(obj as ParamPolynomial);

    /// <inheritdoc/>
    // Skrót.
    public override int GetHashCode()
    {
        // Kod.
        var hash = new HashCode();
        // Dla każdego…
        foreach (RationalFunction c in _coefficients)
        {
            // …dodajemy.
            hash.Add(c);
        }

        // Wynik.
        return hash.ToHashCode();
    }

    /// <summary>Equality of the coefficients.</summary>
    // Operator ==.
    public static bool operator ==(ParamPolynomial? left, ParamPolynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Inequality of the coefficients.</summary>
    // Operator !=.
    public static bool operator !=(ParamPolynomial? left, ParamPolynomial? right) => !(left == right);

    /// <inheritdoc/>
    // Tekst.
    public override string ToString() => ToRational().ToString();
}
