using System.Numerics;

namespace BlokLab.Algebra.Display;

/// <summary>
/// How all numbers of a formula are written: as fractions, or as decimals with at most <see cref="Digits"/> fraction digits
/// (rounded half up, trailing zeros dropped) and a comma or a dot. <see cref="Apply"/> rewrites a display tree, so every formatter shows it.
/// </summary>
public sealed record NumberFormat(NumberStyle Style = NumberStyle.Fraction, int Digits = 3, char Separator = ',')
{
    /// <summary>Exact fractions (<c>1/3</c>).</summary>
    public static NumberFormat Fractions { get; } = new();

    /// <summary>Decimals with <paramref name="digits"/> fraction digits and a comma (<c>0,333</c>).</summary>
    public static NumberFormat Decimals(int digits = 3, char separator = ',') => new(NumberStyle.Decimal, digits, separator);

    /// <summary>The tree with every number written in this format.</summary>
    public MathNode Apply(MathNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (Digits is < 0 or > 30)
        {
            throw new ArgumentOutOfRangeException(nameof(Digits), "Between 0 and 30 digits.");
        }

        return Rewrite(node);
    }

    private MathNode Rewrite(MathNode node) => node switch
    {
        MathNode.Number n => RewriteNumber(n),
        MathNode.Sum s => new MathNode.Sum(new ValueList<MathNode.SumTerm>(s.Terms.Select(t => t with { Node = Rewrite(t.Node) }))),
        MathNode.Product p => new MathNode.Product(Map(p.Factors)),
        MathNode.Fraction f => new MathNode.Fraction(Rewrite(f.Numerator), Rewrite(f.Denominator)),
        MathNode.Power p => new MathNode.Power(Rewrite(p.Base), p.Exponent),
        MathNode.Group g => new MathNode.Group(Rewrite(g.Inner)),
        MathNode.Matrix m => new MathNode.Matrix(new ValueList<ValueList<MathNode>>(m.Rows.Select(Map))),
        MathNode.Equation e => new MathNode.Equation(Map(e.Sides)),
        MathNode.Row r => new MathNode.Row(Map(r.Items)),
        _ => node,
    };

    private ValueList<MathNode> Map(IEnumerable<MathNode> nodes) => new(nodes.Select(Rewrite));

    private MathNode.Number RewriteNumber(MathNode.Number number)
    {
        if (number.Value.IsInteger)
        {
            return number;
        }

        if (Style != NumberStyle.Decimal)
        {
            return new MathNode.Number(number.Value);
        }

        BigInteger scale = BigInteger.Pow(10, Digits);
        BigInteger scaled = ((number.Value.Numerator * scale * 2) + number.Value.Denominator) / (number.Value.Denominator * 2);
        return new MathNode.Number(new BigRational(scaled, scale), NumberStyle.Decimal, Separator);
    }
}
