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

    /// <summary>Negation.</summary>
    public static Polynomial operator -(Polynomial value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Polynomial([.. value._terms.Select(t => (t.Monomial, -t.Coefficient))]);
    }

    /// <summary>Exact sum.</summary>
    public static Polynomial operator +(Polynomial left, Polynomial right) => Combine(left, right, negateRight: false);

    /// <summary>Exact difference.</summary>
    public static Polynomial operator -(Polynomial left, Polynomial right) => Combine(left, right, negateRight: true);

    /// <summary>Exact product.</summary>
    public static Polynomial operator *(Polynomial left, Polynomial right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsZero || right.IsZero)
        {
            return Zero;
        }

        if (left._terms.Length == 1 && left._terms[0].Monomial.IsOne)
        {
            return left._terms[0].Coefficient * right;
        }

        if (right._terms.Length == 1 && right._terms[0].Monomial.IsOne)
        {
            return left * right._terms[0].Coefficient;
        }

        var sums = new Dictionary<Monomial, BigRational>(left._terms.Length * right._terms.Length);
        foreach ((Monomial leftMonomial, BigRational leftCoefficient) in left._terms)
        {
            foreach ((Monomial rightMonomial, BigRational rightCoefficient) in right._terms)
            {
                Monomial monomial = leftMonomial * rightMonomial;
                sums[monomial] = sums.GetValueOrDefault(monomial) + (leftCoefficient * rightCoefficient);
            }
        }

        // Sorting by monomial order makes the result independent of the dictionary's order.
        return new Polynomial([.. sums.Where(t => !t.Value.IsZero).Select(t => (t.Key, t.Value)).OrderBy(t => t.Key)]);
    }

    /// <summary>Adds a constant.</summary>
    public static Polynomial operator +(Polynomial left, BigRational right) => left + Constant(right);

    /// <summary>Adds a constant.</summary>
    public static Polynomial operator +(BigRational left, Polynomial right) => Constant(left) + right;

    /// <summary>Subtracts a constant.</summary>
    public static Polynomial operator -(Polynomial left, BigRational right) => left - Constant(right);

    /// <summary>Subtracts from a constant.</summary>
    public static Polynomial operator -(BigRational left, Polynomial right) => Constant(left) - right;

    /// <summary>Multiplies every coefficient by a constant.</summary>
    public static Polynomial operator *(Polynomial left, BigRational right)
    {
        ArgumentNullException.ThrowIfNull(left);
        if (right.IsZero)
        {
            return Zero;
        }

        return right == BigRational.One ? left : new Polynomial([.. left._terms.Select(t => (t.Monomial, t.Coefficient * right))]);
    }

    /// <summary>Multiplies every coefficient by a constant.</summary>
    public static Polynomial operator *(BigRational left, Polynomial right) => right * left;

    /// <summary>this^<paramref name="exponent"/> by repeated squaring; p^0 = 1 (also 0^0).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The exponent is negative.</exception>
    public Polynomial Pow(int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        Polynomial result = One;
        Polynomial power = this;
        while (exponent > 0)
        {
            if ((exponent & 1) == 1)
            {
                result *= power;
            }

            exponent >>= 1;
            if (exponent > 0)
            {
                power *= power;
            }
        }

        return result;
    }

    /// <summary>Highest exponent of <paramref name="symbol"/> (0 when it does not occur); -1 for <see cref="Zero"/>.</summary>
    public int Degree(Symbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        return IsZero ? -1 : _terms.Max(t => t.Monomial.DegreeOf(symbol));
    }

    /// <summary>
    /// Coefficients as polynomials in the other symbols, from the highest power of <paramref name="symbol"/> down to
    /// the power 0: <c>p = Σ c[i]·symbol^(n−i)</c> with <c>n = Degree(symbol)</c>. Empty for <see cref="Zero"/>;
    /// the first coefficient is never zero.
    /// </summary>
    public IReadOnlyList<Polynomial> CoefficientsIn(Symbol symbol)
    {
        int degree = Degree(symbol);
        if (degree < 0)
        {
            return [];
        }

        var parts = new List<(Monomial, BigRational)>[degree + 1];
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            int exponent = monomial.DegreeOf(symbol);
            Monomial rest = exponent == 0 ? monomial : Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol));
            (parts[degree - exponent] ??= []).Add((rest, coefficient));
        }

        return [.. parts.Select(p => p is null ? Zero : FromTerms(p))];
    }

    /// <summary>The coefficient of the highest power of <paramref name="symbol"/>; <see cref="Zero"/> for zero.</summary>
    public Polynomial LeadingCoefficient(Symbol symbol)
    {
        IReadOnlyList<Polynomial> coefficients = CoefficientsIn(symbol);
        return coefficients.Count == 0 ? Zero : coefficients[0];
    }

    /// <summary><c>Σ c[i]·symbol^(n−i)</c> with <c>n = coefficients.Count − 1</c> (highest power first).</summary>
    public static Polynomial FromCoefficients(Symbol symbol, IReadOnlyList<Polynomial> coefficients)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(coefficients);
        Polynomial result = Zero;
        int degree = coefficients.Count - 1;
        for (int i = 0; i <= degree; i++)
        {
            ArgumentNullException.ThrowIfNull(coefficients[i], nameof(coefficients));
            if (!coefficients[i].IsZero)
            {
                result += coefficients[i] * new Polynomial([(Monomial.Of(symbol, degree - i), BigRational.One)]);
            }
        }

        return result;
    }

    /// <summary>
    /// The symbol with the highest degree; on a tie the first one in <see cref="SymbolOrder"/>.
    /// Null for constants. Used as the main variable of recursive algorithms (division, GCD).
    /// </summary>
    public Symbol? MainVariable
    {
        get
        {
            Symbol? best = null;
            int bestDegree = 0;
            foreach (Symbol symbol in Variables)
            {
                int degree = Degree(symbol);
                if (degree > bestDegree)
                {
                    best = symbol;
                    bestDegree = degree;
                }
            }

            return best;
        }
    }

    /// <summary>Value for the given values of all symbols that occur.</summary>
    /// <exception cref="KeyNotFoundException">A symbol that occurs has no value; the message names it.</exception>
    public BigRational Evaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        BigRational sum = BigRational.Zero;
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            BigRational term = coefficient;
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                if (!values.TryGetValue(symbol, out BigRational value))
                {
                    throw new KeyNotFoundException($"No value for symbol '{symbol.Name}'.");
                }

                term *= value.Pow(exponent);
            }

            sum += term;
        }

        return sum;
    }

    /// <summary>Replaces the symbols that have a value; the other symbols stay.</summary>
    public Polynomial PartialEvaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var terms = new List<(Monomial, BigRational)>(_terms.Length);
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            BigRational newCoefficient = coefficient;
            var remaining = new List<(Symbol, int)>();
            foreach ((Symbol symbol, int exponent) in monomial.Factors)
            {
                if (values.TryGetValue(symbol, out BigRational value))
                {
                    newCoefficient *= value.Pow(exponent);
                }
                else
                {
                    remaining.Add((symbol, exponent));
                }
            }

            terms.Add((remaining.Count == monomial.Factors.Count ? monomial : Monomial.FromFactors(remaining), newCoefficient));
        }

        return FromTerms(terms);
    }

    /// <summary>Replaces every occurrence of <paramref name="symbol"/> by <paramref name="replacement"/>.</summary>
    public Polynomial Substitute(Symbol symbol, Polynomial replacement)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(replacement);

        // Powers of the replacement, computed once each: powers[k] = replacement^k.
        var powers = new List<Polynomial> { One };
        Polynomial result = Zero;
        var unchanged = new List<(Monomial, BigRational)>();
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            int exponent = monomial.DegreeOf(symbol);
            if (exponent == 0)
            {
                unchanged.Add((monomial, coefficient));
                continue;
            }

            while (powers.Count <= exponent)
            {
                powers.Add(powers[^1] * replacement);
            }

            Monomial rest = Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol));
            result += new Polynomial([(rest, coefficient)]) * powers[exponent];
        }

        return result + FromTerms(unchanged);
    }

    // Merges two sorted term lists in linear time.
    private static Polynomial Combine(Polynomial left, Polynomial right, bool negateRight)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (right.IsZero)
        {
            return left;
        }

        if (left.IsZero)
        {
            return negateRight ? -right : right;
        }

        var result = ImmutableArray.CreateBuilder<(Monomial, BigRational)>(left._terms.Length + right._terms.Length);
        int i = 0;
        int j = 0;
        while (i < left._terms.Length || j < right._terms.Length)
        {
            int order = i == left._terms.Length ? 1
                : j == right._terms.Length ? -1
                : left._terms[i].Monomial.CompareTo(right._terms[j].Monomial);
            if (order < 0)
            {
                result.Add(left._terms[i++]);
                continue;
            }

            (Monomial monomial, BigRational coefficient) = right._terms[j++];
            if (negateRight)
            {
                coefficient = -coefficient;
            }

            if (order == 0)
            {
                coefficient += left._terms[i++].Coefficient;
            }

            if (!coefficient.IsZero)
            {
                result.Add((monomial, coefficient));
            }
        }

        return new Polynomial(result.DrainToImmutable());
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
