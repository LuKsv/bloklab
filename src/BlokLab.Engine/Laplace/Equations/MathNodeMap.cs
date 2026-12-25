// Przestrzenie nazw algebry i wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Rewrites a display tree: every node for which the leaf function gives a replacement is replaced, the rest is copied.</summary>
// Zamiana fragmentów drzewa wzoru; klasa statyczna.
public static class MathNodeMap
{
    /// <summary>The tree with <paramref name="replace"/> applied top-down (a replaced node is not entered again).</summary>
    // Zwraca drzewo, w którym replace podmienia wybrane węzły.
    public static MathNode Map(MathNode node, Func<MathNode, MathNode?> replace)
    {
        // Węzeł nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Funkcja nie może być null.
        ArgumentNullException.ThrowIfNull(replace);
        // Funkcja podmienia węzeł…
        if (replace(node) is { } replaced)
        {
            // …zwracamy podmieniony.
            return replaced;
        }

        // Funkcja lokalna: rekurencja.
        MathNode Go(MathNode inner) => Map(inner, replace);
        // Funkcja lokalna: lista dzieci.
        ValueList<MathNode> All(IEnumerable<MathNode> nodes) => new(nodes.Select(Go));
        // Inaczej przechodzimy w dzieci, zależnie od rodzaju węzła…
        return node switch
        {
            // …suma…
            MathNode.Sum s => new MathNode.Sum(new ValueList<MathNode.SumTerm>(s.Terms.Select(t => t with { Node = Go(t.Node) }))),
            // …iloczyn…
            MathNode.Product p => new MathNode.Product(All(p.Factors)),
            // …ułamek…
            MathNode.Fraction f => new MathNode.Fraction(Go(f.Numerator), Go(f.Denominator)),
            // …potęga…
            MathNode.Power p => new MathNode.Power(Go(p.Base), Go(p.Exponent)),
            // …nawias…
            MathNode.Group g => new MathNode.Group(Go(g.Inner)),
            // …macierz…
            MathNode.Matrix m => m with { Rows = new ValueList<ValueList<MathNode>>(m.Rows.Select(All)) },
            // …równanie…
            MathNode.Equation e => new MathNode.Equation(All(e.Sides)),
            // …wiersz…
            MathNode.Row r => new MathNode.Row(All(r.Items)),
            // …pierwiastek…
            MathNode.Root r => new MathNode.Root(Go(r.Radicand), r.Index is null ? null : Go(r.Index)),
            // …funkcja…
            MathNode.Function f => f with { Argument = Go(f.Argument) },
            // …pochodna…
            MathNode.Derivative d => d with { Subject = Go(d.Subject) },
            // …wartość w punkcie…
            MathNode.Evaluated e => new MathNode.Evaluated(Go(e.Expression), Go(e.Point), e.Variable is null ? null : Go(e.Variable)),
            // …granica jednostronna…
            MathNode.OneSided o => o with { Value = Go(o.Value) },
            // …skok…
            MathNode.Step s => new MathNode.Step(Go(s.Argument)),
            // …impuls…
            MathNode.Delta d => new MathNode.Delta(Go(d.Argument)),
            // …wyróżnienie…
            MathNode.Highlight h => h with { Inner = Go(h.Inner) },
            // …skreślenie…
            MathNode.Cancel c => new MathNode.Cancel(Go(c.Inner)),
            // …granica…
            MathNode.Limit l => new MathNode.Limit(Go(l.Expression), Go(l.Variable), Go(l.Target)),
            // …ramka…
            MathNode.Boxed b => new MathNode.Boxed(Go(b.Inner)),
            // …ciąg wyrównany…
            MathNode.AlignedChain c => new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>(c.Rows.Select(r => new MathNode.AlignedRow(r.Left is null ? null : Go(r.Left), Go(r.Right))))),
            // …liść bez zmian.
            _ => node,
        };
    }
}
