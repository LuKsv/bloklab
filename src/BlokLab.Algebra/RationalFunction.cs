using System.Numerics;

namespace BlokLab.Algebra;

/// <summary>
/// Exact rational function: a quotient of two <see cref="Polynomial"/>s, always kept in canonical form, so that two
/// equal functions have equal numerators and equal denominators.
/// </summary>
/// <remarks>
/// Canonical form (docs/MATH.md §7):
/// <list type="number">
/// <item>reduced: the numerator and the denominator have no common factor (divided by <see cref="Polynomial.Gcd"/>);</item>
/// <item>all coefficients of the numerator and of the denominator are integers without a common divisor
/// (so <c>(2G1)/(4G1H1)</c> becomes <c>1/(2H1)</c>, not <c>(1/2)/H1</c>);</item>
/// <item>the sign of the denominator follows the rule of <see cref="Polynomial.PrimitivePart()"/>: with <c>s</c>, the
/// coefficient of its highest power is positive, otherwise the constant term (or the first term) is positive;</item>
/// <item>zero is <c>0/1</c>.</item>
/// </list>
/// </remarks>
public sealed class RationalFunction : IEquatable<RationalFunction>
{
    /// <summary>Creates <paramref name="numerator"/> / <paramref name="denominator"/> in canonical form.</summary>
    /// <exception cref="DivideByZeroException">The denominator is zero.</exception>
    public RationalFunction(Polynomial numerator, Polynomial denominator)
    {
        ArgumentNullException.ThrowIfNull(numerator);
        ArgumentNullException.ThrowIfNull(denominator);
        if (denominator.IsZero)
        {
            throw new DivideByZeroException("A rational function with a zero denominator.");
        }

        (Numerator, Denominator) = Normalize(numerator, denominator, reduced: false);
    }

    // For results that are known to be reduced already (no common factor): only the integer scale and sign are fixed.
    private RationalFunction(Polynomial numerator, Polynomial denominator, bool reduced)
    {
        (Numerator, Denominator) = Normalize(numerator, denominator, reduced);
    }

    /// <summary>The zero function, 0/1.</summary>
    public static RationalFunction Zero { get; } = new(Polynomial.Zero, Polynomial.One);

    /// <summary>The constant 1, 1/1.</summary>
    public static RationalFunction One { get; } = new(Polynomial.One, Polynomial.One);

    /// <summary>The numerator (canonical form, see the remarks of the type).</summary>
    public Polynomial Numerator { get; }

    /// <summary>The denominator (canonical form, see the remarks of the type); never zero.</summary>
    public Polynomial Denominator { get; }

    /// <summary>True for the zero function.</summary>
    public bool IsZero => Numerator.IsZero;

    /// <summary>The polynomial as a rational function (denominator 1 up to the integer normalization).</summary>
    public static RationalFunction FromPolynomial(Polynomial polynomial) => new(polynomial, Polynomial.One);

    /// <summary>A single symbol, e.g. <c>G1</c> or <c>s</c>.</summary>
    public static RationalFunction Of(Symbol symbol) => FromPolynomial(Polynomial.Of(symbol));

    /// <summary>A constant.</summary>
    public static RationalFunction Constant(BigRational value) => FromPolynomial(Polynomial.Constant(value));

    /// <summary>The polynomial as a rational function.</summary>
    public static implicit operator RationalFunction(Polynomial polynomial) => FromPolynomial(polynomial);

    /// <summary>The constant as a rational function.</summary>
    public static implicit operator RationalFunction(BigRational value) => Constant(value);

    /// <summary>The integer as a rational function.</summary>
    public static implicit operator RationalFunction(int value) => Constant(value);

    /// <summary>−f.</summary>
    public static RationalFunction operator -(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Negate();
    }

    /// <summary>Sum over the least common multiple of the denominators.</summary>
    public static RationalFunction operator +(RationalFunction left, RationalFunction right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsZero)
        {
            return right;
        }

        if (right.IsZero)
        {
            return left;
        }

        // a/b + c/d with g = gcd(b, d): (a·(d/g) + c·(b/g)) / lcm(b, d), where lcm(b, d) = (b/g)·d.
        Polynomial gcd = Polynomial.Gcd(left.Denominator, right.Denominator);
        Polynomial leftRest = Quotient(left.Denominator, gcd);
        Polynomial rightRest = Quotient(right.Denominator, gcd);
        Polynomial numerator = (left.Numerator * rightRest) + (right.Numerator * leftRest);
        return new RationalFunction(numerator, leftRest * right.Denominator);
    }

    /// <summary>Difference, <c>left + (−right)</c>.</summary>
    public static RationalFunction operator -(RationalFunction left, RationalFunction right)
    {
        ArgumentNullException.ThrowIfNull(right);
        return left + right.Negate();
    }

    /// <summary>Product; common factors are cancelled crosswise before multiplying.</summary>
    public static RationalFunction operator *(RationalFunction left, RationalFunction right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.IsZero || right.IsZero)
        {
            return Zero;
        }

        // (a/b)·(c/d) with a, b coprime and c, d coprime: cancel gcd(a, d) and gcd(c, b); the result is reduced.
        Polynomial gcdAD = Polynomial.Gcd(left.Numerator, right.Denominator);
        Polynomial gcdCB = Polynomial.Gcd(right.Numerator, left.Denominator);
        Polynomial numerator = Quotient(left.Numerator, gcdAD) * Quotient(right.Numerator, gcdCB);
        Polynomial denominator = Quotient(left.Denominator, gcdCB) * Quotient(right.Denominator, gcdAD);
        return new RationalFunction(numerator, denominator, reduced: true);
    }

    /// <summary>Quotient, <c>left · right⁻¹</c>.</summary>
    /// <exception cref="DivideByZeroException"><paramref name="right"/> is zero.</exception>
    public static RationalFunction operator /(RationalFunction left, RationalFunction right)
    {
        ArgumentNullException.ThrowIfNull(right);
        return left * right.Inverse();
    }

    /// <summary>−f.</summary>
    public RationalFunction Negate() => IsZero ? this : new RationalFunction(-Numerator, Denominator, reduced: true);

    /// <summary>1/f.</summary>
    /// <exception cref="DivideByZeroException">The function is zero.</exception>
    public RationalFunction Inverse() =>
        IsZero
            ? throw new DivideByZeroException("The inverse of the zero function.")
            : new RationalFunction(Denominator, Numerator, reduced: true);

    /// <summary>f^exponent; a negative exponent gives the power of the inverse (f must not be zero then); f^0 = 1.</summary>
    /// <exception cref="DivideByZeroException">A negative exponent of the zero function.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="exponent"/> is <see cref="int.MinValue"/>.</exception>
    public RationalFunction Pow(int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(exponent, int.MinValue);
        if (exponent < 0)
        {
            return Inverse().Pow(-exponent);
        }

        // Powers of coprime polynomials are coprime.
        return exponent == 0 ? One : new RationalFunction(Numerator.Pow(exponent), Denominator.Pow(exponent), reduced: true);
    }

    /// <summary>The symbols of the numerator and the denominator, in <see cref="SymbolOrder"/>.</summary>
    public IReadOnlyList<Symbol> Variables =>
        [.. Numerator.Variables.Union(Denominator.Variables).Order(SymbolOrder.Comparer)];

    /// <summary>Exact value for the given values of all symbols.</summary>
    /// <exception cref="KeyNotFoundException">A symbol has no value.</exception>
    /// <exception cref="DivideByZeroException">The denominator is zero at this point.</exception>
    public BigRational Evaluate(IReadOnlyDictionary<Symbol, BigRational> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        BigRational denominator = Denominator.Evaluate(values);
        if (denominator.IsZero)
        {
            throw new DivideByZeroException($"The denominator {Denominator} is zero at this point.");
        }

        return Numerator.Evaluate(values) / denominator;
    }

    /// <summary>Replaces every occurrence of <paramref name="symbol"/> by <paramref name="value"/>.</summary>
    public RationalFunction Substitute(Symbol symbol, RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        ArgumentNullException.ThrowIfNull(value);
        return SubstituteAll(new Dictionary<Symbol, RationalFunction> { [symbol] = value });
    }

    /// <summary>
    /// Replaces the symbols simultaneously (a value may contain replaced symbols; they are not replaced again).
    /// Symbols without a value stay.
    /// </summary>
    /// <exception cref="DivideByZeroException">The result has a zero denominator.</exception>
    public RationalFunction SubstituteAll(IReadOnlyDictionary<Symbol, RationalFunction> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        (Polynomial topN, Polynomial topD) = SubstituteInto(Numerator, values);
        (Polynomial bottomN, Polynomial bottomD) = SubstituteInto(Denominator, values);

        // (topN/topD) / (bottomN/bottomD)
        if (bottomN.IsZero)
        {
            throw new DivideByZeroException("After the substitution the denominator is zero.");
        }

        return new RationalFunction(topN * bottomD, topD * bottomN);
    }

    /// <summary>Exact equivalence by cross-multiplication: N1·D2 − N2·D1 = 0.</summary>
    public static bool IsEquivalent(RationalFunction a, RationalFunction b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return ((a.Numerator * b.Denominator) - (b.Numerator * a.Denominator)).IsZero;
    }

    /// <summary>
    /// Fast probabilistic equality test (Schwartz–Zippel): compares the values at <paramref name="points"/> random rational
    /// points (from <paramref name="seed"/>), skipping points where a denominator is zero. Different functions agree at a
    /// random point only with a tiny probability; equal functions always pass.
    /// </summary>
    public static bool ProbablyEqual(RationalFunction a, RationalFunction b, int seed, int points = 3)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 1);
        Symbol[] symbols = [.. a.Variables.Union(b.Variables).Order(SymbolOrder.Comparer)];
        var random = new Random(seed);
        var values = new Dictionary<Symbol, BigRational>();
        int checkedPoints = 0;
        for (int attempt = 0; checkedPoints < points; attempt++)
        {
            if (attempt >= MaxAttemptsPerPoint * points)
            {
                throw new InvalidOperationException("Could not find points where the denominators are not zero.");
            }

            foreach (Symbol symbol in symbols)
            {
                values[symbol] = new BigRational(random.Next(-RandomRange, RandomRange + 1), random.Next(1, RandomRange + 1));
            }

            BigRational denominatorA = a.Denominator.Evaluate(values);
            BigRational denominatorB = b.Denominator.Evaluate(values);
            if (denominatorA.IsZero || denominatorB.IsZero)
            {
                continue;
            }

            // a.N/a.D = b.N/b.D  ⇔  a.N·b.D = b.N·a.D (both denominators are non-zero here).
            if (a.Numerator.Evaluate(values) * denominatorB != b.Numerator.Evaluate(values) * denominatorA)
            {
                return false;
            }

            checkedPoints++;
        }

        return true;
    }

    private const int RandomRange = 1000;
    private const int MaxAttemptsPerPoint = 50;

    // p with the symbols replaced, as numerator/denominator polynomials: for each replaced x = n/d of degree k in p,
    // p is multiplied by d^k, so every term c·x^e·rest becomes c·n^e·d^(k−e)·rest (a polynomial); the denominator is Π d^k.
    private static (Polynomial Numerator, Polynomial Denominator) SubstituteInto(Polynomial p, IReadOnlyDictionary<Symbol, RationalFunction> values)
    {
        var replaced = new List<(Symbol Symbol, int Degree, List<Polynomial> NumeratorPowers, List<Polynomial> DenominatorPowers)>();
        Polynomial denominator = Polynomial.One;
        foreach (Symbol symbol in p.Variables)
        {
            if (values.TryGetValue(symbol, out RationalFunction? value))
            {
                ArgumentNullException.ThrowIfNull(value, nameof(values));
                int degree = p.Degree(symbol);
                List<Polynomial> numeratorPowers = Powers(value.Numerator, degree);
                List<Polynomial> denominatorPowers = Powers(value.Denominator, degree);
                replaced.Add((symbol, degree, numeratorPowers, denominatorPowers));
                denominator *= denominatorPowers[degree];
            }
        }

        if (replaced.Count == 0)
        {
            return (p, Polynomial.One);
        }

        Polynomial numerator = Polynomial.Zero;
        foreach ((Monomial monomial, BigRational coefficient) in p.Terms)
        {
            Polynomial term = Polynomial.FromTerms([(Monomial.FromFactors(monomial.Factors.Where(f => !values.ContainsKey(f.Symbol))), coefficient)]);
            foreach ((Symbol symbol, int degree, List<Polynomial> numeratorPowers, List<Polynomial> denominatorPowers) in replaced)
            {
                int exponent = monomial.DegreeOf(symbol);
                term *= numeratorPowers[exponent] * denominatorPowers[degree - exponent];
            }

            numerator += term;
        }

        return (numerator, denominator);
    }

    // [1, p, p², ..., p^n]
    private static List<Polynomial> Powers(Polynomial p, int n)
    {
        var powers = new List<Polynomial>(n + 1) { Polynomial.One };
        for (int k = 1; k <= n; k++)
        {
            powers.Add(powers[^1] * p);
        }

        return powers;
    }

    private static (Polynomial Numerator, Polynomial Denominator) Normalize(Polynomial numerator, Polynomial denominator, bool reduced)
    {
        if (numerator.IsZero)
        {
            return (Polynomial.Zero, Polynomial.One);
        }

        // 1. Reduce by the gcd (skipped when one side is a constant: then the gcd is 1).
        if (!reduced && !numerator.IsConstant && !denominator.IsConstant)
        {
            Polynomial gcd = Polynomial.Gcd(numerator, denominator);
            if (gcd != Polynomial.One)
            {
                numerator = Quotient(numerator, gcd);
                denominator = Quotient(denominator, gcd);
            }
        }

        // 2. Common integer scale: divide both by the joint content gcd(content(N), content(D)), with the sign
        //    that makes the denominator normal.
        denominator.PrimitivePart(out BigRational denominatorFactor);
        BigRational scale = RationalGcd(numerator.NumericContent, denominator.NumericContent);
        if (denominatorFactor.Sign < 0)
        {
            scale = -scale;
        }

        if (scale == BigRational.One)
        {
            return (numerator, denominator);
        }

        BigRational inverse = scale.Inverse();
        return (numerator * inverse, denominator * inverse);
    }

    // gcd of two positive rationals in lowest terms: gcd of the numerators over lcm of the denominators.
    private static BigRational RationalGcd(BigRational a, BigRational b)
    {
        BigInteger numerator = BigInteger.GreatestCommonDivisor(a.Numerator, b.Numerator);
        BigInteger denominator = a.Denominator / BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator) * b.Denominator;
        return new BigRational(numerator, denominator);
    }

    private static Polynomial Quotient(Polynomial dividend, Polynomial divisor) =>
        divisor == Polynomial.One ? dividend : Polynomial.TryDivideExact(dividend, divisor, out Polynomial? quotient)
            ? quotient
            : throw new InvalidOperationException($"Internal error: the gcd {divisor} does not divide {dividend}.");

    /// <inheritdoc/>
    public bool Equals(RationalFunction? other) =>
        other is not null && Numerator == other.Numerator && Denominator == other.Denominator;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as RationalFunction);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    /// <summary>Structural equality of the canonical forms (equal functions are equal).</summary>
    public static bool operator ==(RationalFunction? left, RationalFunction? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Negation of <see cref="op_Equality"/>.</summary>
    public static bool operator !=(RationalFunction? left, RationalFunction? right) => !(left == right);

    /// <summary>Plain text such as <c>G1/(1 - G1*H1)</c>, for debugging and test messages.</summary>
    public override string ToString()
    {
        if (Denominator == Polynomial.One)
        {
            return Numerator.ToString();
        }

        return $"{Wrap(Numerator)}/{Wrap(Denominator)}";
    }

    private static string Wrap(Polynomial p)
    {
        string text = p.ToString();
        return p.Terms.Count > 1 || (p.Terms.Count == 1 && !p.Terms[0].Monomial.IsOne && p.Terms[0].Coefficient != BigRational.One) || text.Contains('/', StringComparison.Ordinal)
            ? $"({text})"
            : text;
    }
}
