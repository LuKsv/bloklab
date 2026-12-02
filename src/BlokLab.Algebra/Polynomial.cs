using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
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
        int degree = Degree(symbol);
        return degree < 0 ? Zero : CoefficientOf(symbol, degree);
    }

    // The coefficient of symbol^exponent (a polynomial in the other symbols), without building the others.
    private Polynomial CoefficientOf(Symbol symbol, int exponent)
    {
        var terms = ImmutableArray.CreateBuilder<(Monomial, BigRational)>();
        foreach ((Monomial monomial, BigRational coefficient) in _terms)
        {
            if (monomial.DegreeOf(symbol) == exponent)
            {
                terms.Add((exponent == 0 ? monomial : Monomial.FromFactors(monomial.Factors.Where(f => f.Symbol != symbol)), coefficient));
            }
        }

        // Removing the same power of one symbol keeps distinct monomials distinct, but not their order.
        return exponent == 0 ? new Polynomial(terms.ToImmutable()) : FromTerms(terms);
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

    /// <summary>
    /// Exact division: true and <paramref name="quotient"/> = <paramref name="dividend"/> / <paramref name="divisor"/>
    /// when the remainder is zero; otherwise false.
    /// </summary>
    /// <remarks>
    /// Algorithm: a single-term divisor divides term by term. Otherwise long division with respect to the
    /// divisor's main variable x: the leading coefficient (in x) of the dividend is divided exactly by the
    /// divisor's leading coefficient, recursively (they have fewer variables), until the degree in x drops
    /// below the divisor's. In Q[x1..xn] (a unique factorization domain) b | a implies lc(b) | lc(a),
    /// so a failure at any point means b does not divide a.
    /// </remarks>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    public static bool TryDivideExact(Polynomial dividend, Polynomial divisor, [NotNullWhen(true)] out Polynomial? quotient)
    {
        ArgumentNullException.ThrowIfNull(dividend);
        ArgumentNullException.ThrowIfNull(divisor);
        if (divisor.IsZero)
        {
            throw new DivideByZeroException("Division of a polynomial by zero.");
        }

        quotient = null;
        if (dividend.IsZero)
        {
            quotient = Zero;
            return true;
        }

        if (divisor._terms.Length == 1)
        {
            return TryDivideByTerm(dividend, divisor._terms[0].Monomial, divisor._terms[0].Coefficient, out quotient);
        }

        Symbol x = divisor.MainVariable!;
        int divisorDegree = divisor.Degree(x);
        Polynomial divisorLeading = divisor.LeadingCoefficient(x);
        Polynomial remainder = dividend;
        Polynomial result = Zero;
        int remainderDegree = remainder.Degree(x);
        while (!remainder.IsZero && remainderDegree >= divisorDegree)
        {
            if (!TryDivideExact(remainder.CoefficientOf(x, remainderDegree), divisorLeading, out Polynomial? leadingQuotient))
            {
                return false;
            }

            Polynomial step = leadingQuotient * Power(x, remainderDegree - divisorDegree);
            result += step;
            remainder -= step * divisor;
            remainderDegree = remainder.Degree(x);
        }

        if (!remainder.IsZero)
        {
            return false;
        }

        quotient = result;
        return true;
    }

    /// <summary>
    /// Pseudo-remainder of <paramref name="dividend"/> by <paramref name="divisor"/> with respect to <paramref name="symbol"/>:
    /// the remainder of <c>lc(divisor)^(n − m + 1) · dividend</c> divided by <c>divisor</c>, where n and m are the degrees in
    /// <paramref name="symbol"/> and lc is the leading coefficient in it. Needs no division of coefficients.
    /// When n &lt; m the result is the dividend.
    /// </summary>
    /// <exception cref="DivideByZeroException">The divisor is zero.</exception>
    public static Polynomial PseudoRemainder(Polynomial dividend, Polynomial divisor, Symbol symbol)
    {
        ArgumentNullException.ThrowIfNull(dividend);
        ArgumentNullException.ThrowIfNull(divisor);
        ArgumentNullException.ThrowIfNull(symbol);
        if (divisor.IsZero)
        {
            throw new DivideByZeroException("Pseudo-division of a polynomial by zero.");
        }

        int divisorDegree = divisor.Degree(symbol);
        int dividendDegree = dividend.Degree(symbol);
        if (dividendDegree < divisorDegree)
        {
            return dividend;
        }

        Polynomial divisorLeading = divisor.LeadingCoefficient(symbol);
        Polynomial remainder = dividend;
        int unusedFactors = dividendDegree - divisorDegree + 1;
        int remainderDegree = dividendDegree;
        while (!remainder.IsZero && remainderDegree >= divisorDegree)
        {
            Polynomial step = remainder.CoefficientOf(symbol, remainderDegree) * Power(symbol, remainderDegree - divisorDegree);
            remainder = (divisorLeading * remainder) - (step * divisor);
            remainderDegree = remainder.Degree(symbol);
            unusedFactors--;
        }

        return divisorLeading.Pow(unusedFactors) * remainder;
    }

    /// <summary>
    /// Positive rational content: gcd of the coefficients' numerators over lcm of their denominators, so that
    /// every coefficient divided by it is an integer and these integers are coprime. 0 for <see cref="Zero"/>.
    /// </summary>
    public BigRational NumericContent
    {
        get
        {
            BigInteger numeratorGcd = BigInteger.Zero;
            BigInteger denominatorLcm = BigInteger.One;
            foreach ((_, BigRational coefficient) in _terms)
            {
                numeratorGcd = BigInteger.GreatestCommonDivisor(numeratorGcd, coefficient.Numerator);
                denominatorLcm = denominatorLcm / BigInteger.GreatestCommonDivisor(denominatorLcm, coefficient.Denominator) * coefficient.Denominator;
            }

            return IsZero ? BigRational.Zero : new BigRational(numeratorGcd, denominatorLcm);
        }
    }

    /// <summary>The greatest monomial dividing every term (<see cref="Monomial.One"/> for constants and zero).</summary>
    public Monomial MonomialContent
    {
        get
        {
            if (IsZero)
            {
                return Monomial.One;
            }

            Monomial result = _terms[0].Monomial;
            for (int i = 1; i < _terms.Length && !result.IsOne; i++)
            {
                result = Monomial.Gcd(result, _terms[i].Monomial);
            }

            return result;
        }
    }

    /// <summary>
    /// Primitive part: integer, coprime coefficients with the sign of docs/MATH.md §7 (when the polynomial
    /// depends on <c>s</c>, the coefficient of the highest power of <c>s</c> is normalized the same way and must be
    /// positive; otherwise the constant term, or when there is none the first term, is positive).
    /// <see cref="Zero"/> for zero.
    /// </summary>
    public Polynomial PrimitivePart() => PrimitivePart(out _);

    /// <summary>Like <see cref="PrimitivePart()"/>; <paramref name="factor"/> satisfies <c>this = factor · result</c> (0 for zero).</summary>
    public Polynomial PrimitivePart(out BigRational factor)
    {
        if (IsZero)
        {
            factor = BigRational.Zero;
            return Zero;
        }

        factor = NormalSign() < 0 ? -NumericContent : NumericContent;
        return factor == BigRational.One ? this : this * factor.Inverse();
    }

    /// <summary>
    /// Greatest common divisor in primitive form (<see cref="PrimitivePart()"/>): gcd(0, 0) = 0, gcd(a, 0) = pp(a),
    /// and 1 when either argument is a non-zero constant. Works for any number of variables.
    /// </summary>
    /// <remarks>
    /// <para>Recursive algorithm with primitive polynomial remainder sequences, over Q[x1..xn] (constants are units):</para>
    /// <list type="number">
    /// <item>Fast paths: zero, constants, and the common monomial content gcd(mc(a), mc(b)) is taken out first, so a
    /// single-term argument finishes immediately.</item>
    /// <item>Pick a variable x (one that occurs in only one argument if any, otherwise a common one of the lowest degree).
    /// View a and b as polynomials in x with coefficients in the other variables.</item>
    /// <item>The content in x, cont_x(p), is the gcd of these coefficients, computed recursively (they have fewer
    /// variables). Then gcd(a, b) = gcd(cont_x(a), cont_x(b)) · gcd(pp_x(a), pp_x(b)) with pp_x(p) = p / cont_x(p)
    /// (Gauss's lemma). When x occurs in only one argument, say b, simply gcd(a, b) = gcd(a, coefficients of b),
    /// which usually reaches 1 after a few coefficients.</item>
    /// <item>gcd of the primitive parts: Euclid's algorithm with pseudo-remainders, each made primitive in x:
    /// (a, b) ← (b, pp_x(prem(a, b, x))). Pseudo-remainders need no fractions; it stops at zero (the gcd is the last
    /// non-zero element) or at a non-zero element free of x (then the gcd is 1).</item>
    /// </list>
    /// <para>The result is normalized with <see cref="PrimitivePart()"/>, so it is unique.</para>
    /// </remarks>
    public static Polynomial Gcd(Polynomial a, Polynomial b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.IsZero)
        {
            return b.PrimitivePart();
        }

        if (b.IsZero)
        {
            return a.PrimitivePart();
        }

        if (a.IsConstant || b.IsConstant)
        {
            return One;
        }

        Monomial contentA = a.MonomialContent;
        Monomial contentB = b.MonomialContent;
        Monomial commonMonomial = Monomial.Gcd(contentA, contentB);
        Polynomial rest = GcdOfNonZero(DivideByMonomial(a, contentA), DivideByMonomial(b, contentB));
        return (rest * new Polynomial([(commonMonomial, BigRational.One)])).PrimitivePart();
    }

    // gcd of non-zero polynomials, up to a constant factor.
    private static Polynomial GcdOfNonZero(Polynomial a, Polynomial b)
    {
        if (a.IsConstant || b.IsConstant)
        {
            return One;
        }

        if (ProvablyCoprime(a, b))
        {
            return One;
        }

        Symbol x = ChooseGcdVariable(a, b);
        if (a.Degree(x) == 0)
        {
            return GcdWithCoefficients(a, b, x);
        }

        if (b.Degree(x) == 0)
        {
            return GcdWithCoefficients(b, a, x);
        }

        Polynomial contentA = GcdWithCoefficients(Zero, a, x);
        Polynomial contentB = GcdWithCoefficients(Zero, b, x);
        Polynomial content = Gcd(contentA, contentB);
        Polynomial primitiveA = DivideExactly(a, contentA);
        Polynomial primitiveB = DivideExactly(b, contentB);
        if (primitiveA.Degree(x) == 0 || primitiveB.Degree(x) == 0)
        {
            return content;
        }

        return content * PrimitiveRemainderSequenceGcd(primitiveA, primitiveB, x);
    }

    // gcd(g, c1, c2, ...) over the coefficients ci of p in x (the smallest first, so that it reaches 1 early).
    // With g = 0 this is the content of p in x; with g free of x it is gcd(g, p).
    private static Polynomial GcdWithCoefficients(Polynomial g, Polynomial p, Symbol x)
    {
        foreach (Polynomial coefficient in p.CoefficientsIn(x).Where(c => !c.IsZero).OrderBy(c => c._terms.Length))
        {
            g = Gcd(g, coefficient);
            if (g.IsConstant)
            {
                return One;
            }
        }

        return g;
    }

    // Euclid's algorithm for polynomials primitive in x, both of positive degree in x.
    private static Polynomial PrimitiveRemainderSequenceGcd(Polynomial a, Polynomial b, Symbol x)
    {
        if (a.Degree(x) < b.Degree(x))
        {
            (a, b) = (b, a);
        }

        while (true)
        {
            Polynomial remainder = PseudoRemainder(a, b, x);
            if (remainder.IsZero)
            {
                return b;
            }

            if (remainder.Degree(x) == 0)
            {
                return One;
            }

            (a, b) = (b, DivideExactly(remainder, GcdWithCoefficients(Zero, remainder, x)).PrimitivePart());
        }
    }

    // Fast exact proof that gcd(a, b) is a constant, for the common case of coprime multivariate arguments (the
    // remainder sequences of the general algorithm are slow there). For each variable x common to a and b, the other
    // variables get fixed small integer values. When the leading coefficient of a in x does not vanish there and the
    // two univariate images have a constant gcd, then deg_x gcd(a, b) = 0: with a = g·h, lc_x(g) divides lc_x(a), so
    // the image of g keeps its degree in x and divides both images. When this holds for every common variable, the
    // gcd is free of all of them, hence constant (a variable in only one argument cannot occur in the gcd).
    // False means only "not proven"; the general algorithm then decides.
    private static bool ProvablyCoprime(Polynomial a, Polynomial b)
    {
        List<Symbol> common = [.. a.Variables.Intersect(b.Variables).Order(SymbolOrder.Comparer)];
        if (common.Count < 2)
        {
            return false;
        }

        List<Symbol> all = [.. a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer)];
        foreach (Symbol x in common)
        {
            if (!ImagesCoprimeIn(a, b, x, all))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ImagesCoprimeIn(Polynomial a, Polynomial b, Symbol x, List<Symbol> all)
    {
        const int Attempts = 3;
        int degree = a.Degree(x);
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            var values = new Dictionary<Symbol, BigRational>();
            for (int k = 0; k < all.Count; k++)
            {
                if (all[k] != x)
                {
                    values[all[k]] = 2 + k + (attempt * all.Count);
                }
            }

            Polynomial imageA = a.PartialEvaluate(values);
            if (imageA.Degree(x) != degree)
            {
                continue; // The leading coefficient vanishes here; try other values.
            }

            Polynomial imageB = b.PartialEvaluate(values);
            return imageB.IsZero ? false : Gcd(imageA, imageB).Degree(x) == 0;
        }

        return false;
    }

    // A variable occurring in only one argument (the first in SymbolOrder) if there is one, because then the
    // recursion goes straight to the contents; otherwise the common variable of the lowest degree.
    private static Symbol ChooseGcdVariable(Polynomial a, Polynomial b)
    {
        Symbol? best = null;
        int bestDegree = int.MaxValue;
        foreach (Symbol symbol in a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer))
        {
            int degreeA = a.Degree(symbol);
            int degreeB = b.Degree(symbol);
            int degree = degreeA == 0 || degreeB == 0 ? 0 : Math.Max(degreeA, degreeB);
            if (degree < bestDegree)
            {
                best = symbol;
                bestDegree = degree;
            }
        }

        return best!;
    }

    private static Polynomial DivideByMonomial(Polynomial p, Monomial monomial) =>
        monomial.IsOne ? p : DivideExactly(p, new Polynomial([(monomial, BigRational.One)]));

    private static Polynomial DivideExactly(Polynomial dividend, Polynomial divisor) =>
        divisor == One ? dividend : TryDivideExact(dividend, divisor, out Polynomial? quotient)
            ? quotient
            : throw new InvalidOperationException($"Internal error: {divisor} does not divide {dividend}.");

    // Sign that the normalized form must make positive (docs/MATH.md §7).
    private int NormalSign() =>
        Degree(Symbol.S) > 0 ? LeadingCoefficient(Symbol.S).NormalSign() : _terms[0].Coefficient.Sign;

    // symbol^exponent as a polynomial.
    private static Polynomial Power(Symbol symbol, int exponent) => new([(Monomial.Of(symbol, exponent), BigRational.One)]);

    private static bool TryDivideByTerm(Polynomial dividend, Monomial monomial, BigRational coefficient, out Polynomial? quotient)
    {
        quotient = null;
        var terms = ImmutableArray.CreateBuilder<(Monomial, BigRational)>(dividend._terms.Length);
        foreach ((Monomial m, BigRational c) in dividend._terms)
        {
            if (!m.TryDivide(monomial, out Monomial? q))
            {
                return false;
            }

            terms.Add((q, c / coefficient));
        }

        // Dividing every monomial by the same monomial keeps their order (a monomial order), so the terms stay sorted.
        quotient = new Polynomial(terms.DrainToImmutable());
        return true;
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
