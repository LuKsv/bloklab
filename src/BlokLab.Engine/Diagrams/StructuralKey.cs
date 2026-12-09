using System.Text;

namespace BlokLab.Engine.Diagrams;

/// <summary>
/// Computes the structural key of a diagram: a text that does not depend on ids, names, positions or the order of
/// elements, only on the kinds of elements, the connections, the signs of summing inputs and the transfer functions of
/// the blocks (in canonical form, parameter values substituted). Two diagrams that differ only in those things get the
/// same key; any change of a sign, a connection or a transfer function gives another one.
/// </summary>
/// <remarks>
/// Colour refinement ranks the elements; ties (for example two identical parallel blocks) are broken by trying each
/// candidate and keeping the smallest result, so the key is exact. A diagram with so many symmetric elements that the
/// search would exceed its budget gets a key starting with <c>~</c>, which is still deterministic but may be different
/// for two equal diagrams (the caller then just sees a state as new).
/// </remarks>
internal static class StructuralKey
{
    private const int SearchBudget = 4000;

    /// <summary>The key of <paramref name="diagram"/>.</summary>
    public static string Of(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        int count = diagram.Elements.Length;
        Dictionary<string, int> index = new(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            index[diagram.Elements[i].Id] = i;
        }

        string[] labels = [.. diagram.Elements.Select(element => Label(element, diagram))];
        (int From, int To, string Label)[] edges =
        [
            .. diagram.Wires.Select(wire => (
                index[wire.From.ElementId],
                index[wire.To.ElementId],
                diagram.Elements[index[wire.To.ElementId]] is SumElement sum ? (sum.Inputs[wire.To.Index].Sign == Sign.Plus ? "+" : "-") : "")),
        ];

        int[] colors = Rank(labels.Select(label => label).ToArray());
        int budget = SearchBudget;
        string? best = null;
        Search(Refine(colors, edges), edges, labels, ref best, ref budget);
        return (budget < 0 ? "~" : "") + best;
    }

    private static string Label(Element element, Diagram diagram) => element switch
    {
        InputElement => "in",
        OutputElement => "out",
        BranchElement => "branch",
        SumElement => "sum",
        BlockElement block => "block:" + Transfer(block, diagram),
        _ => throw new ArgumentException($"Unknown element {element.GetType().Name}.", nameof(element)),
    };

    private static string Transfer(BlockElement block, Diagram diagram)
    {
        if (block.Value is null)
        {
            return "symbol " + block.Name;
        }

        try
        {
            return BlockValues.Resolve(block, diagram).ToString();
        }
        catch (FormatException)
        {
            return "text " + block.Value;
        }
    }

    // Ranks of the distinct values in ordinal order: invariant under renaming and reordering.
    private static int[] Rank(string[] signatures)
    {
        string[] distinct = [.. signatures.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        Dictionary<string, int> rank = new(StringComparer.Ordinal);
        for (int i = 0; i < distinct.Length; i++)
        {
            rank[distinct[i]] = i;
        }

        return [.. signatures.Select(signature => rank[signature])];
    }

    private static int[] Refine(int[] colors, (int From, int To, string Label)[] edges)
    {
        int classes = colors.Distinct().Count();
        while (true)
        {
            List<string>[] incoming = [.. colors.Select(_ => new List<string>())];
            List<string>[] outgoing = [.. colors.Select(_ => new List<string>())];
            foreach ((int from, int to, string label) in edges)
            {
                incoming[to].Add($"{label}{colors[from]}");
                outgoing[from].Add($"{label}{colors[to]}");
            }

            string[] signatures =
            [
                .. colors.Select((color, node) =>
                    $"{color:D6}|{string.Join(",", incoming[node].Order(StringComparer.Ordinal))}|{string.Join(",", outgoing[node].Order(StringComparer.Ordinal))}"),
            ];
            int[] next = Rank(signatures);
            int nextClasses = next.Distinct().Count();
            if (nextClasses == classes)
            {
                return next;
            }

            (colors, classes) = (next, nextClasses);
        }
    }

    private static void Search(int[] colors, (int From, int To, string Label)[] edges, string[] labels, ref string? best, ref int budget)
    {
        if (--budget < 0)
        {
            best ??= Leaf(colors, edges, labels);
            return;
        }

        IGrouping<int, int>? tied = Enumerable.Range(0, colors.Length)
            .GroupBy(node => colors[node])
            .OrderBy(group => group.Key)
            .FirstOrDefault(group => group.Count() > 1);
        if (tied is null)
        {
            string key = Leaf(colors, edges, labels);
            if (best is null || string.CompareOrdinal(key, best) < 0)
            {
                best = key;
            }

            return;
        }

        foreach (int node in tied)
        {
            string[] marked = [.. colors.Select((color, other) => $"{color:D6}{(other == node ? "0" : "1")}")];
            Search(Refine(Rank(marked), edges), edges, labels, ref best, ref budget);
            if (budget < 0)
            {
                return;
            }
        }
    }

    // All colours are different: the elements and wires in the order of their colours.
    private static string Leaf(int[] colors, (int From, int To, string Label)[] edges, string[] labels)
    {
        int[] order = [.. Enumerable.Range(0, colors.Length).OrderBy(node => colors[node]).ThenBy(node => labels[node], StringComparer.Ordinal)];
        int[] position = new int[colors.Length];
        for (int i = 0; i < order.Length; i++)
        {
            position[order[i]] = i;
        }

        StringBuilder text = new();
        text.Append(string.Join(";", order.Select(node => labels[node])));
        text.Append('|');
        text.Append(string.Join(";", edges
            .Select(edge => $"{position[edge.From]}>{position[edge.To]}{edge.Label}")
            .Order(StringComparer.Ordinal)));
        return text.ToString();
    }
}
