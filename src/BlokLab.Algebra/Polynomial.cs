using System.Collections.Immutable;
using System.Text;

namespace BlokLab.Algebra;

/// <summary>
/// Immutable sparse polynomial in any number of symbols with exact rational coefficients.
/// Terms are sorted by <see cref="Monomial"/> order (ascending), every monomial occurs once
/// and no coefficient is zero, so equal polynomials have equal term lists.
/// </summary>
public sealed class Polynomial : IEquatable<Polynomial>
{
    private readonly ImmutableArray<(Monomial Monomial, BigRational Coefficient)> _terms;
    private readonly int _hashCode;

    // Trusted: sorted by monomial order, distinct monomials, non-zero coefficients.
    private Polynomial(ImmutableArray<(Monomial Monomial, BigRational Coefficient)> terms)
    {
        _terms = terms;
        var hash = new HashCode();
        foreach ((Monomial monomial, BigRational coefficient) in terms)
        {
            hash.Add(monomial);
            hash.Add(coefficient);
        }

        _hashCode = hash.ToHashCode();
    }

    /// <summary>The zero polynomial (no terms).</summary>
    public static Polynomial Zero { get; } = new([]);

    /// <summary>The constant 1.</summary>
    public static Polynomial One { get; } = Constant(BigRational.One);

    /// <summary>Terms sorted by monomial order (constant first); coefficients are never zero.</summary>
    public IReadOnlyList<(Monomial Monomial, BigRational Coefficient)> Terms => _terms;

    /// <summary>True for the zero polynomial.</summary>
    public bool IsZero => _terms.IsEmpty;

    /// <summary>True when no symbol occurs (zero included).</summary>
    public bool IsConstant => _terms.IsEmpty || (_terms.Length == 1 && _terms[0].Monomial.IsOne);

    /// <summary>All symbols that occur, sorted by <see cref="SymbolOrder"/>.</summary>
    public IReadOnlyList<Symbol> Variables =>
        [.. _terms.SelectMany(t => t.Monomial.Factors.Select(f => f.Symbol)).Distinct().Order(SymbolOrder.Comparer)];

    /// <summary>The constant <paramref name="value"/> (zero gives <see cref="Zero"/>).</summary>
    public static Polynomial Constant(BigRational value) =>
        value.IsZero ? Zero : new Polynomial([(Monomial.One, value)]);

    /// <summary>The polynomial consisting of the single symbol <paramref name="symbol"/>.</summary>
    public static Polynomial Of(Symbol symbol) => new([(Monomial.Of(symbol), BigRational.One)]);

    /// <summary>Sum of the given terms; equal monomials are combined and zero coefficients dropped.</summary>
    public static Polynomial FromTerms(IEnumerable<(Monomial Monomial, BigRational Coefficient)> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);
        var sums = new SortedDictionary<Monomial, BigRational>();
        foreach ((Monomial monomial, BigRational coefficient) in terms)
        {
            ArgumentNullException.ThrowIfNull(monomial, nameof(terms));
            sums[monomial] = sums.GetValueOrDefault(monomial) + coefficient;
        }

        return new Polynomial([.. sums.Where(t => !t.Value.IsZero).Select(t => (t.Key, t.Value))]);
    }

    /// <inheritdoc />
    public bool Equals(Polynomial? other) =>
        other is not null && (ReferenceEquals(this, other) || (_hashCode == other._hashCode && _terms.SequenceEqual(other._terms)));

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Polynomial);

    /// <inheritdoc />
    public override int GetHashCode() => _hashCode;

    /// <summary>Value equality.</summary>
    public static bool operator ==(Polynomial? left, Polynomial? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Value inequality.</summary>
    public static bool operator !=(Polynomial? left, Polynomial? right) => !(left == right);

    /// <summary>Diagnostic text in term order, e.g. <c>1 + 2*G1 - 1/2*G1^2*H1</c>; <c>0</c> for zero.</summary>
    public override string ToString()
    {
        if (IsZero)
        {
            return "0";
        }

        var text = new StringBuilder();
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            BigRational magnitude = coefficient.Abs();
            if (text.Length == 0)
            {
                text.Append(coefficient.Sign < 0 ? "-" : "");
            }
            else
            {
                text.Append(coefficient.Sign < 0 ? " - " : " + ");
            }

            if (monomial.IsOne)
            {
                text.Append(magnitude);
            }
            else if (magnitude == BigRational.One)
            {
                text.Append(monomial);
            }
            else
            {
                text.Append(magnitude).Append('*').Append(monomial);
            }
        }

        return text.ToString();
    }
}
