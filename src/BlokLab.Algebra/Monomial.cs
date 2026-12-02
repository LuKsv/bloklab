using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace BlokLab.Algebra;

/// <summary>
/// Immutable product of symbols with positive integer exponents, e.g. <c>G1²H1</c>; <see cref="One"/> is the empty product.
/// Factors are kept sorted by <see cref="SymbolOrder"/>, each symbol at most once.
/// Order (<see cref="CompareTo"/>): total degree ascending, then lexicographically by <see cref="SymbolOrder"/>
/// (reading the monomial as a word of symbols: <c>G1² &lt; G1G2 &lt; G2²</c>).
/// </summary>
public sealed class Monomial : IEquatable<Monomial>, IComparable<Monomial>
{
    private readonly ImmutableArray<(Symbol Symbol, int Exponent)> _factors;
    private readonly int _hashCode;

    // Trusted: sorted by SymbolOrder, distinct symbols, exponents > 0.
    private Monomial(ImmutableArray<(Symbol Symbol, int Exponent)> factors)
    {
        _factors = factors;
        int degree = 0;
        var hash = new HashCode();
        foreach ((Symbol symbol, int exponent) in factors)
        {
            degree = checked(degree + exponent);
            hash.Add(symbol);
            hash.Add(exponent);
        }

        Degree = degree;
        _hashCode = hash.ToHashCode();
    }

    /// <summary>The empty product (constant 1).</summary>
    public static Monomial One { get; } = new([]);

    /// <summary>Factors sorted by <see cref="SymbolOrder"/>; every exponent is positive.</summary>
    public IReadOnlyList<(Symbol Symbol, int Exponent)> Factors => _factors;

    /// <summary>Total degree: the sum of all exponents (0 for <see cref="One"/>).</summary>
    public int Degree { get; }

    /// <summary>True for the empty product.</summary>
    public bool IsOne => _factors.IsEmpty;

    /// <summary><paramref name="symbol"/>^<paramref name="exponent"/>; exponent 0 gives <see cref="One"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is negative.</exception>
    public static Monomial Of(Symbol symbol, int exponent = 1)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        return exponent == 0 ? One : new Monomial([(symbol, exponent)]);
    }

    /// <summary>Product of the given powers; repeated symbols are combined, zero exponents dropped.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An exponent is negative.</exception>
    public static Monomial FromFactors(IEnumerable<(Symbol Symbol, int Exponent)> factors)
    {
        ArgumentNullException.ThrowIfNull(factors);
        var exponents = new SortedDictionary<Symbol, int>(SymbolOrder.Comparer);
        foreach ((Symbol symbol, int exponent) in factors)
        {
            ArgumentNullException.ThrowIfNull(symbol, nameof(factors));
            ArgumentOutOfRangeException.ThrowIfNegative(exponent, nameof(factors));
            exponents[symbol] = checked(exponents.GetValueOrDefault(symbol) + exponent);
        }

        return new Monomial([.. exponents.Where(e => e.Value > 0).Select(e => (e.Key, e.Value))]);
    }

    /// <summary>Exponent of <paramref name="symbol"/>; 0 when it does not occur.</summary>
    public int DegreeOf(Symbol symbol)
    {
        foreach ((Symbol s, int exponent) in _factors)
        {
            if (s == symbol)
            {
                return exponent;
            }
        }

        return 0;
    }

    /// <summary>Product: exponents of equal symbols add up.</summary>
    public static Monomial operator *(Monomial left, Monomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsOne)
        {
            return right;
        }

        if (right.IsOne)
        {
            return left;
        }

        var result = ImmutableArray.CreateBuilder<(Symbol, int)>(left._factors.Length + right._factors.Length);
        int i = 0;
        int j = 0;
        while (i < left._factors.Length || j < right._factors.Length)
        {
            int order = i == left._factors.Length ? 1
                : j == right._factors.Length ? -1
                : SymbolOrder.Comparer.Compare(left._factors[i].Symbol, right._factors[j].Symbol);
            if (order < 0)
            {
                result.Add(left._factors[i++]);
            }
            else if (order > 0)
            {
                result.Add(right._factors[j++]);
            }
            else
            {
                result.Add((left._factors[i].Symbol, checked(left._factors[i++].Exponent + right._factors[j++].Exponent)));
            }
        }

        return new Monomial(result.DrainToImmutable());
    }

    /// <summary>
    /// this / <paramref name="divisor"/> when every exponent of the divisor is at most the exponent here;
    /// otherwise false (the quotient would not be a monomial).
    /// </summary>
    public bool TryDivide(Monomial divisor, [NotNullWhen(true)] out Monomial? quotient)
    {
        ArgumentNullException.ThrowIfNull(divisor);
        quotient = null;
        var result = ImmutableArray.CreateBuilder<(Symbol, int)>(_factors.Length);
        int j = 0;
        foreach ((Symbol symbol, int exponent) in _factors)
        {
            int remaining = exponent;
            if (j < divisor._factors.Length && divisor._factors[j].Symbol == symbol)
            {
                remaining -= divisor._factors[j++].Exponent;
                if (remaining < 0)
                {
                    return false;
                }
            }

            if (remaining > 0)
            {
                result.Add((symbol, remaining));
            }
        }

        // A divisor symbol that does not occur here stops j (both lists are sorted the same way).
        if (j < divisor._factors.Length)
        {
            return false;
        }

        quotient = new Monomial(result.DrainToImmutable());
        return true;
    }

    /// <summary>Greatest common divisor: common symbols with the smaller exponent.</summary>
    public static Monomial Gcd(Monomial a, Monomial b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var result = ImmutableArray.CreateBuilder<(Symbol, int)>();
        foreach ((Symbol symbol, int exponent) in a._factors)
        {
            int common = Math.Min(exponent, b.DegreeOf(symbol));
            if (common > 0)
            {
                result.Add((symbol, common));
            }
        }

        return new Monomial(result.ToImmutable());
    }

    /// <inheritdoc />
    public int CompareTo(Monomial? other)
    {
        if (other is null)
        {
            return 1;
        }

        int result = Degree.CompareTo(other.Degree);
        if (result != 0)
        {
            return result;
        }

        // Same degree: compare as words of symbols, e.g. G1G1H1 vs G1G2H1.
        for (int i = 0; i < _factors.Length && i < other._factors.Length; i++)
        {
            (Symbol x, int xExponent) = _factors[i];
            (Symbol y, int yExponent) = other._factors[i];
            result = SymbolOrder.Comparer.Compare(x, y);
            if (result != 0)
            {
                return result;
            }

            if (xExponent != yExponent)
            {
                // The word with more copies of the shared symbol has it where the other has a later symbol.
                return yExponent.CompareTo(xExponent);
            }
        }

        // Equal degree and equal prefix: the factor lists are equal.
        return 0;
    }

    /// <inheritdoc />
    public bool Equals(Monomial? other) =>
        other is not null && (ReferenceEquals(this, other) || (_hashCode == other._hashCode && _factors.SequenceEqual(other._factors)));

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Monomial);

    /// <inheritdoc />
    public override int GetHashCode() => _hashCode;

    /// <summary>Value equality.</summary>
    public static bool operator ==(Monomial? left, Monomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Value inequality.</summary>
    public static bool operator !=(Monomial? left, Monomial? right) => !(left == right);

    /// <summary>Diagnostic text such as <c>G1^2*H1</c>; <c>1</c> for <see cref="One"/>.</summary>
    public override string ToString()
    {
        if (IsOne)
        {
            return "1";
        }

        var text = new StringBuilder();
        foreach ((Symbol symbol, int exponent) in _factors)
        {
            if (text.Length > 0)
            {
                text.Append('*');
            }

            text.Append(symbol.Name);
            if (exponent > 1)
            {
                text.Append('^').Append(exponent);
            }
        }

        return text.ToString();
    }
}
