// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// Reduces the passive parts seen from the input source to one <see cref="ImpedanceTree"/> (ELE-004): other voltage sources
/// are short circuits and other current sources are open (superposition), parallel parts are joined, a node with two parts
/// joins them in series. Null when the circuit is not series-parallel (e.g. a bridge).
/// </summary>
// Zwijanie obwodu do drzewa połączeń szeregowych i równoległych.
public static class SeriesParallelReduction
{
    /// <summary>The network between the terminals of the input source, directed from its plus terminal; null when it cannot be reduced.</summary>
    // Dwójnik między zaciskami źródła wejściowego (od plusa) albo null.
    public static ImpedanceTree? Reduce(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Źródło wejściowe.
        if (circuit.InputSource is not { } input)
        {
            // Bez wejścia nie ma czego zwijać.
            return null;
        }

        // Zbiory węzłów zwartych przez pozostałe źródła napięcia.
        Dictionary<int, int> parent = [];
        // Korzeń węzła.
        int Root(int node)
        {
            // W górę do korzenia.
            while (parent.TryGetValue(node, out int up) && up != node)
            {
                // Następny.
                node = up;
            }

            // Korzeń.
            return node;
        }

        // Każde inne źródło napięcia to zwarcie.
        foreach (VoltageSourcePart source in circuit.Parts.OfType<VoltageSourcePart>().Where(part => part.Name != input.Name))
        {
            // Łączymy węzły.
            parent[Root(source.Plus)] = Root(source.Minus);
        }

        // Zaciski źródła wejściowego.
        int a = Root(input.Plus);
        // Drugi zacisk.
        int b = Root(input.Minus);
        // Źródło zwarte: nie ma dwójnika.
        if (a == b)
        {
            // Brak.
            return null;
        }

        // Gałęzie: elementy bierne między korzeniami węzłów (zwarte elementy odpadają).
        List<Edge> edges = [.. circuit.Parts.OfType<PassivePart>().Select(part => new Edge(Root(part.Plus), Root(part.Minus), new ImpedanceTree.Leaf(part))).Where(edge => edge.From != edge.To)];
        // Zwijamy, dopóki coś się zmienia.
        while (Parallel(edges) || Series(edges, a, b))
        {
            // Kolejny obrót.
        }

        // Została jedna gałąź między zaciskami: to cały dwójnik.
        if (edges is [Edge only] && only.Touches(a) && only.Touches(b))
        {
            // Kierunek od plusa źródła.
            return only.From == a ? only.Tree : only.Tree.Flip();
        }

        // Obwód nie jest szeregowo-równoległy.
        return null;
    }

    // Łączy pierwszą parę gałęzi o tych samych końcach.
    private static bool Parallel(List<Edge> edges)
    {
        // Każda para gałęzi.
        for (int i = 0; i < edges.Count; i++)
        {
            // Druga gałąź.
            for (int j = i + 1; j < edges.Count; j++)
            {
                // Te same końce.
                if (edges[j].Touches(edges[i].From) && edges[j].Touches(edges[i].To))
                {
                    // Druga gałąź w kierunku pierwszej.
                    ImpedanceTree second = edges[j].From == edges[i].From ? edges[j].Tree : edges[j].Tree.Flip();
                    // Gałąź równoległa w miejscu pierwszej.
                    edges[i] = edges[i] with { Tree = ImpedanceTree.InParallel(edges[i].Tree, second) };
                    // Drugą usuwamy.
                    edges.RemoveAt(j);
                    // Zmiana.
                    return true;
                }
            }
        }

        // Bez zmian.
        return false;
    }

    // Łączy szeregowo dwie gałęzie w węźle wewnętrznym, który ma tylko je.
    private static bool Series(List<Edge> edges, int a, int b)
    {
        // Węzły wewnętrzne (poza zaciskami) w kolejności.
        foreach (int node in edges.SelectMany(edge => new[] { edge.From, edge.To }).Distinct().Where(node => node != a && node != b).Order())
        {
            // Gałęzie węzła.
            Edge[] touching = [.. edges.Where(edge => edge.Touches(node))];
            // Węzeł z jedną gałęzią: przez nią nie płynie prąd, więc odpada.
            if (touching.Length == 1)
            {
                // Usuwamy.
                edges.Remove(touching[0]);
                // Zmiana.
                return true;
            }

            // Tylko węzły z dwiema gałęziami.
            if (touching.Length != 2)
            {
                // Następny węzeł.
                continue;
            }

            // Pierwsza gałąź skierowana do węzła.
            Edge first = touching[0].To == node ? touching[0] : touching[0].Reversed();
            // Druga skierowana od węzła.
            Edge second = touching[1].From == node ? touching[1] : touching[1].Reversed();
            // Usuwamy obie.
            edges.Remove(touching[0]);
            // Drugą też.
            edges.Remove(touching[1]);
            // Pętla bez źródła (oba końce w jednym węźle) nie niesie prądu i odpada; inaczej gałąź szeregowa.
            if (first.From != second.To)
            {
                // Nowa gałąź.
                edges.Add(new Edge(first.From, second.To, ImpedanceTree.InSeries(first.Tree, second.Tree)));
            }

            // Zmiana.
            return true;
        }

        // Bez zmian.
        return false;
    }

    // Gałąź: dwójnik skierowany od węzła From do węzła To.
    private sealed record Edge(int From, int To, ImpedanceTree Tree)
    {
        // Czy gałąź dotyka węzła.
        public bool Touches(int node) => From == node || To == node;

        // Ta sama gałąź w drugą stronę.
        public Edge Reversed() => new(To, From, Tree.Flip());
    }
}
