using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Exact square roots of rational numbers in the solutions of equations (D26): √d (d square-free) is a reserved symbol
/// <c>r_sqrtd</c> inside <see cref="RationalFunction"/>, so every value is a + b√d with a and b rational functions of the
/// parameters. <see cref="Reduce(RationalFunction)"/> applies (√d)² = d and frees the denominator from √d, which makes the
/// form unique, so equality and zero are exact. For display the symbol becomes the root sign (<see cref="Rewrite"/>).
/// </summary>
public static class Surds
{
    private const string Prefix = "sqrt";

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

    /// <summary>True when <paramref name="symbol"/> is a square root, not a parameter.</summary>
    public static bool IsSurd(Symbol symbol) => RadicandOf(symbol) is not null;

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
        Symbol[] roots = [.. value.Variables.Where(IsSurd)];
        if (roots.Length == 0)
        {
            return value;
        }

        Polynomial numerator = value.Numerator;
        Polynomial denominator = value.Denominator;
        foreach (Symbol root in roots)
        {
            denominator = ReducePolynomial(denominator, root);
            numerator = ReducePolynomial(numerator, root);
            if (denominator.Degree(root) > 0)
            {
                // (a + b√d) · (a − b√d) = a² − b²d.
                // CoefficientsIn lists the highest power first: [b, a] for a + b√d.
                IReadOnlyList<Polynomial> parts = denominator.CoefficientsIn(root);
                Polynomial conjugate = parts[1] - (parts[0] * Polynomial.Of(root));
                denominator = ReducePolynomial(denominator * conjugate, root);
                numerator = ReducePolynomial(numerator * conjugate, root);
            }
        }

        foreach (Symbol root in roots)
        {
            numerator = ReducePolynomial(numerator, root);
        }

        return new RationalFunction(numerator, denominator);
    }

    /// <summary>The polynomial in s with every coefficient reduced.</summary>
    public static ParamPolynomial Reduce(ParamPolynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return polynomial.Ascending.Any(c => c.Variables.Any(IsSurd)) ? ParamPolynomial.FromAscending(polynomial.Ascending.Select(Reduce)) : polynomial;
    }

    /// <summary>True when the value has only roots and numbers (√2, 1 + √3): it is never zero unless it is 0.</summary>
    public static bool IsNumberWithRoots(Polynomial polynomial)
    {
        ArgumentNullException.ThrowIfNull(polynomial);
        return polynomial.Variables.All(IsSurd);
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

    // Σ cₖ√dᵏ = Σ cₖ d^⌊k/2⌋ √d^(k mod 2).
    private static Polynomial ReducePolynomial(Polynomial polynomial, Symbol root)
    {
        IReadOnlyList<Polynomial> parts = [.. polynomial.CoefficientsIn(root).Reverse()];
        if (parts.Count <= 2)
        {
            return polynomial;
        }

        BigRational d = new(RadicandOf(root)!.Value);
        Polynomial even = Polynomial.Zero;
        Polynomial odd = Polynomial.Zero;
        BigRational power = BigRational.One;
        for (int k = 0; k < parts.Count; k += 2)
        {
            even += parts[k] * power;
            if (k + 1 < parts.Count)
            {
                odd += parts[k + 1] * power;
            }

            power *= d;
        }

        return even + (odd * Polynomial.Of(root));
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
}
