using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Exact square roots of rational numbers in the solutions of equations (D26): √d (d square-free) is a reserved symbol
/// <c>r_sqrtd</c> inside <see cref="RationalFunction"/>, so every value is a + b√d with a and b rational functions of the
/// parameters. <see cref="Reduce(RationalFunction)"/> applies (√d)² = d and frees the denominator from √d, which makes the
/// form unique, so equality and zero are exact. For display the symbol becomes the root sign (<see cref="Rewrite"/>).
/// A root of an expression with parameters (ω with ω² = k/m) is a named symbol defined by <see cref="Define"/> while an
/// equation is solved; inside that scope it is reduced the same way.
/// </summary>
public static class Surds
{
    private const string Prefix = "sqrt";

    private static readonly AsyncLocal<ImmutableDictionary<Symbol, RationalFunction>?> Defined = new();

    /// <summary>
    /// Until the returned scope is disposed, every symbol of <paramref name="roots"/> is the positive root of its square
    /// (e.g. ω with ω² = k/m): <see cref="Reduce(RationalFunction)"/> applies the square.
    /// </summary>
    public static IDisposable Define(IEnumerable<(Symbol Root, RationalFunction Square)> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ImmutableDictionary<Symbol, RationalFunction>? before = Defined.Value;
        ImmutableDictionary<Symbol, RationalFunction> now = before ?? ImmutableDictionary<Symbol, RationalFunction>.Empty;
        foreach ((Symbol root, RationalFunction square) in roots)
        {
            now = now.SetItem(root, square);
        }

        Defined.Value = now;
        return new Scope(before);
    }

    /// <summary>The square of a root symbol (d for √d, k/m for ω defined by <see cref="Define"/>), otherwise null.</summary>
    public static RationalFunction? SquareOf(Symbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        if (RadicandOf(symbol) is { } d)
        {
            return ParamValue.Of(new BigRational(d));
        }

        return Defined.Value is { } defined && defined.TryGetValue(symbol, out RationalFunction? square) ? square : null;
    }

    /// <summary>The symbol of √<paramref name="radicand"/> (radicand square-free, at least 2).</summary>
    public static Symbol Of(BigInteger radicand) => new($"r_{Prefix}{radicand}");

    /// <summary>The radicand when <paramref name="symbol"/> is a square root, otherwise null.</summary>
    public static BigInteger? RadicandOf(Symbol symbol)
    {
        ArgumentNullException.ThrowIfNull(symbol);
        return symbol.Letter == 'r' && symbol.Number is null && symbol.Subscript is { } subscript && subscript.StartsWith(Prefix, StringComparison.Ordinal)
            && BigInteger.TryParse(subscript.AsSpan(Prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out BigInteger d) && d > 1
            ? d
            : null;
    }

    /// <summary>True when <paramref name="symbol"/> is a square root of a number, not a parameter.</summary>
    public static bool IsSurd(Symbol symbol) => RadicandOf(symbol) is not null;

    /// <summary>True when <paramref name="symbol"/> is a root: of a number or defined by <see cref="Define"/>.</summary>
    public static bool IsRoot(Symbol symbol) => SquareOf(symbol) is not null;

    /// <summary>√<paramref name="square"/> for a non-negative rational: rational when it is a square, otherwise k·√d with d square-free.</summary>
    public static RationalFunction Sqrt(BigRational square)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(square.Sign);
        // √(p/q) = √(pq)/q, √(pq) = k√d.
        BigInteger product = square.Numerator * square.Denominator;
        (BigInteger k, BigInteger d) = SquareFree(product);
        RationalFunction outside = ParamValue.Of(new BigRational(k, square.Denominator));
        return d.IsOne ? outside : outside * RationalFunction.Of(Of(d));
    }

    /// <summary>The value with (√d)² = d applied and no root in the denominator; unchanged when it has no roots.</summary>
    public static RationalFunction Reduce(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        (Symbol Root, RationalFunction Square)[] roots = [.. value.Variables.Select(v => (Root: v, Square: SquareOf(v))).Where(p => p.Square is not null).Select(p => (p.Root, p.Square!))];
        if (roots.Length == 0)
        {
            return value;
        }

        foreach ((Symbol root, RationalFunction square) in roots)
        {
            // (N)/(a + b·r) · (a − b·r)/(a − b·r) = N(a − b·r)/(a² − b²·r²).
            (RationalFunction a, RationalFunction b) = Split(value.Denominator, root, square);
            if (!b.IsZero)
            {
                RationalFunction conjugate = a - (b * RationalFunction.Of(root));
                value = (RationalFunction.FromPolynomial(value.Numerator) * conjugate) / ((a * a) - (b * b * square));
            }
        }

        foreach ((Symbol root, RationalFunction square) in roots)
        {
            (RationalFunction even, RationalFunction odd) = Split(value.Numerator, root, square);
            value = (even + (odd * RationalFunction.Of(root))) / RationalFunction.FromPolynomial(value.Denominator);
        }

        return value;
    }

    /// <summary>
    /// The value for display: B·r with r a root defined by <see cref="Define"/> is shown as (B·r²)/r when that is
    /// simpler, e.g. ζω_d/(ω(1 − ζ²)) as ζω/ω_d. Not for computing (the result is not reduced).
    /// </summary>
    public static RationalFunction ForDisplay(RationalFunction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Defined.Value is not { } defined)
        {
            return value;
        }

        foreach ((Symbol root, RationalFunction square) in defined)
        {
            (RationalFunction even, RationalFunction odd) = Split(value.Numerator, root, RationalFunction.One);
            if (!even.IsZero || odd.IsZero || value.Denominator.Degree(root) > 0)
            {
                continue;
            }

            RationalFunction b = odd / RationalFunction.FromPolynomial(value.Denominator);
            RationalFunction inverse = b * square;
            if (Size(inverse) < Size(b))
            {
                return new RationalFunction(inverse.Numerator, inverse.Denominator * Polynomial.Of(root));
            }
        }

        return value;
    }

    private static int Size(RationalFunction value) => value.Numerator.Terms.Count + value.Denominator.Terms.Count;

    /// <summary>The polynomial in s with every coefficient reduced.</summary>
    public static ParamPolynomial Reduce(ParamPolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return polynomial.Ascending.Any(c => c.Variables.Any(IsRoot)) ? ParamPolynomial.FromAscending(polynomial.Ascending.Select(Reduce)) : polynomial;
    }

    /// <summary>True when the value has only roots and numbers (√2, 1 + √3): it is never zero unless it is 0.</summary>
    public static bool IsNumberWithRoots(Polynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return polynomial.Variables.All(IsRoot);
    }

    /// <summary>The display tree with every root symbol shown as √d.</summary>
    public static MathNode Rewrite(MathNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node switch
        {
            MathNode.Symbol { Letter: "r", Subscript: { } sub } when sub.StartsWith(Prefix, StringComparison.Ordinal) && BigInteger.TryParse(sub.AsSpan(Prefix.Length), System.Globalization.CultureInfo.InvariantCulture, out BigInteger d)
                => new MathNode.Root(new MathNode.Number(new BigRational(d))),
            MathNode.Sum s => new MathNode.Sum(new ValueList<MathNode.SumTerm>(s.Terms.Select(t => t with { Node = Rewrite(t.Node) }))),
            MathNode.Product p => new MathNode.Product(Map(p.Factors)),
            MathNode.Fraction f => new MathNode.Fraction(Rewrite(f.Numerator), Rewrite(f.Denominator)),
            MathNode.Power p => new MathNode.Power(Rewrite(p.Base), Rewrite(p.Exponent)),
            MathNode.Group g => new MathNode.Group(Rewrite(g.Inner)),
            MathNode.Matrix m => m with { Rows = new ValueList<ValueList<MathNode>>(m.Rows.Select(Map)) },
            MathNode.Equation e => new MathNode.Equation(Map(e.Sides)),
            MathNode.Row r => new MathNode.Row(Map(r.Items)),
            MathNode.Root r => new MathNode.Root(Rewrite(r.Radicand), r.Index is null ? null : Rewrite(r.Index)),
            MathNode.Function f => f with { Argument = Rewrite(f.Argument) },
            MathNode.Derivative d => d with { Subject = Rewrite(d.Subject) },
            MathNode.Evaluated e => new MathNode.Evaluated(Rewrite(e.Expression), Rewrite(e.Point), e.Variable is null ? null : Rewrite(e.Variable)),
            MathNode.OneSided o => o with { Value = Rewrite(o.Value) },
            MathNode.Step s => new MathNode.Step(Rewrite(s.Argument)),
            MathNode.Delta d => new MathNode.Delta(Rewrite(d.Argument)),
            MathNode.Highlight h => h with { Inner = Rewrite(h.Inner) },
            MathNode.Cancel c => new MathNode.Cancel(Rewrite(c.Inner)),
            MathNode.Limit l => new MathNode.Limit(Rewrite(l.Expression), Rewrite(l.Variable), Rewrite(l.Target)),
            MathNode.Boxed b => new MathNode.Boxed(Rewrite(b.Inner)),
            MathNode.AlignedChain c => new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>(c.Rows.Select(r => new MathNode.AlignedRow(r.Left is null ? null : Rewrite(r.Left), Rewrite(r.Right))))),
            _ => node,
        };
    }

    private static ValueList<MathNode> Map(IEnumerable<MathNode> nodes) => new(nodes.Select(Rewrite));

    // Σ cₖ·rᵏ = (Σ c₂ⱼ·qʲ) + (Σ c₂ⱼ₊₁·qʲ)·r with q = r².
    private static (RationalFunction Even, RationalFunction Odd) Split(Polynomial polynomial, Symbol root, RationalFunction square)
    {
        IReadOnlyList<Polynomial> parts = [.. polynomial.CoefficientsIn(root).Reverse()];
        if (parts.Count == 0)
        {
            return (RationalFunction.Zero, RationalFunction.Zero);
        }

        RationalFunction even = RationalFunction.Zero;
        RationalFunction odd = RationalFunction.Zero;
        RationalFunction power = RationalFunction.One;
        for (int k = 0; k < parts.Count; k += 2)
        {
            even += RationalFunction.FromPolynomial(parts[k]) * power;
            if (k + 1 < parts.Count)
            {
                odd += RationalFunction.FromPolynomial(parts[k + 1]) * power;
            }

            power *= square;
        }

        return (even, odd);
    }

    // n = k²·d with d square-free (trial division; a large prime factor left over stays in d).
    private static (BigInteger K, BigInteger D) SquareFree(BigInteger n)
    {
        BigInteger k = BigInteger.One;
        BigInteger d = BigInteger.One;
        BigInteger rest = n;
        for (BigInteger p = 2; p * p <= rest && p < 1_000_000; p += p == 2 ? 1 : 2)
        {
            int count = 0;
            while ((rest % p).IsZero)
            {
                rest /= p;
                count++;
            }

            k *= BigInteger.Pow(p, count / 2);
            if (count % 2 == 1)
            {
                d *= p;
            }
        }

        BigInteger root = IntegerSquareRoot(rest);
        if (root * root == rest)
        {
            k *= root;
        }
        else
        {
            d *= rest;
        }

        return (k, d);
    }

    private static BigInteger IntegerSquareRoot(BigInteger n)
    {
        if (n < 2)
        {
            return n;
        }

        // Newton's method on integers (no floating point in the symbolic part).
        BigInteger x = n;
        BigInteger y = (x + 1) / 2;
        while (y < x)
        {
            x = y;
            y = (x + (n / x)) / 2;
        }

        return x;
    }

    private sealed class Scope(ImmutableDictionary<Symbol, RationalFunction>? before) : IDisposable
    {
        public void Dispose() => Defined.Value = before;
    }
}
