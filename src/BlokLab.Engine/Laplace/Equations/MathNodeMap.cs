using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Rewrites a display tree: every node for which the leaf function gives a replacement is replaced, the rest is copied.</summary>
public static class MathNodeMap
{
    /// <summary>The tree with <paramref name="replace"/> applied top-down (a replaced node is not entered again).</summary>
    public static MathNode Map(MathNode node, Func<MathNode, MathNode?> replace)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(replace);
        if (replace(node) is { } replaced)
        {
            return replaced;
        }

        MathNode Go(MathNode inner) => Map(inner, replace);
        ValueList<MathNode> All(IEnumerable<MathNode> nodes) => new(nodes.Select(Go));
        return node switch
        {
            MathNode.Sum s => new MathNode.Sum(new ValueList<MathNode.SumTerm>(s.Terms.Select(t => t with { Node = Go(t.Node) }))),
            MathNode.Product p => new MathNode.Product(All(p.Factors)),
            MathNode.Fraction f => new MathNode.Fraction(Go(f.Numerator), Go(f.Denominator)),
            MathNode.Power p => new MathNode.Power(Go(p.Base), Go(p.Exponent)),
            MathNode.Group g => new MathNode.Group(Go(g.Inner)),
            MathNode.Matrix m => m with { Rows = new ValueList<ValueList<MathNode>>(m.Rows.Select(All)) },
            MathNode.Equation e => new MathNode.Equation(All(e.Sides)),
            MathNode.Row r => new MathNode.Row(All(r.Items)),
            MathNode.Root r => new MathNode.Root(Go(r.Radicand), r.Index is null ? null : Go(r.Index)),
            MathNode.Function f => f with { Argument = Go(f.Argument) },
            MathNode.Derivative d => d with { Subject = Go(d.Subject) },
            MathNode.Evaluated e => new MathNode.Evaluated(Go(e.Expression), Go(e.Point), e.Variable is null ? null : Go(e.Variable)),
            MathNode.OneSided o => o with { Value = Go(o.Value) },
            MathNode.Step s => new MathNode.Step(Go(s.Argument)),
            MathNode.Delta d => new MathNode.Delta(Go(d.Argument)),
            MathNode.Highlight h => h with { Inner = Go(h.Inner) },
            MathNode.Cancel c => new MathNode.Cancel(Go(c.Inner)),
            MathNode.Limit l => new MathNode.Limit(Go(l.Expression), Go(l.Variable), Go(l.Target)),
            MathNode.Boxed b => new MathNode.Boxed(Go(b.Inner)),
            MathNode.AlignedChain c => new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>(c.Rows.Select(r => new MathNode.AlignedRow(r.Left is null ? null : Go(r.Left), Go(r.Right))))),
            _ => node,
        };
    }
}
