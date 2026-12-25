// Budowanie napisów.
using System.Text;

// Przestrzeń nazw modelu schematu.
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
// Klucz struktury: ten sam dla schematów różniących się tylko nazwami i kolejnością; klasa statyczna.
internal static class StructuralKey
{
    // Limit przeszukiwania.
    private const int SearchBudget = 4000;

    /// <summary>The key of <paramref name="diagram"/>.</summary>
    // Klucz schematu.
    public static string Of(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Liczba elementów.
        int count = diagram.Elements.Length;
        // Numer elementu po id.
        Dictionary<string, int> index = new(StringComparer.Ordinal);
        // Dla każdego elementu…
        for (int i = 0; i < count; i++)
        {
            // …numer.
            index[diagram.Elements[i].Id] = i;
        }

        // Etykiety elementów.
        string[] labels = [.. diagram.Elements.Select(element => Label(element, diagram))];
        // Krawędzie: skąd, dokąd, znak wejścia sumatora.
        (int From, int To, string Label)[] edges =
        [
            .. diagram.Wires.Select(wire => (
                index[wire.From.ElementId],
                index[wire.To.ElementId],
                diagram.Elements[index[wire.To.ElementId]] is SumElement sum ? (sum.Inputs[wire.To.Index].Sign == Sign.Plus ? "+" : "-") : "")),
        ];

        // Kolory startowe z etykiet.
        int[] colors = Rank(labels.Select(label => label).ToArray());
        // Limit.
        int budget = SearchBudget;
        // Najlepszy klucz.
        string? best = null;
        // Szukamy najmniejszego klucza.
        Search(Refine(colors, edges), edges, labels, ref best, ref budget);
        // Klucz; „~” gdy przekroczono limit.
        return (budget < 0 ? "~" : "") + best;
    }

    // Etykieta elementu zależy od rodzaju.
    private static string Label(Element element, Diagram diagram) => element switch
    {
        // Wejście.
        InputElement => "in",
        // Wyjście.
        OutputElement => "out",
        // Rozgałęzienie.
        BranchElement => "branch",
        // Sumator.
        SumElement => "sum",
        // Blok z transmitancją.
        BlockElement block => "block:" + Transfer(block, diagram),
        // Nieznany rodzaj: błąd programu.
        _ => throw new ArgumentException($"Unknown element {element.GetType().Name}.", nameof(element)),
    };

    // Transmitancja bloku jako tekst.
    private static string Transfer(BlockElement block, Diagram diagram)
    {
        // Bez wartości…
        if (block.Value is null)
        {
            // …nazwa jako symbol.
            return "symbol " + block.Name;
        }

        // Próbujemy…
        try
        {
            // …transmitancję.
            return BlockValues.Resolve(block, diagram).ToString();
        }
        // Błędny wzór…
        catch (FormatException)
        {
            // …sam tekst.
            return "text " + block.Value;
        }
    }

    // Ranks of the distinct values in ordinal order: invariant under renaming and reordering.
    // Pozycje kolejnych wartości.
    private static int[] Rank(string[] signatures)
    {
        // Wartości różne, posortowane.
        string[] distinct = [.. signatures.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        // Pozycja wartości.
        Dictionary<string, int> rank = new(StringComparer.Ordinal);
        // Dla każdej…
        for (int i = 0; i < distinct.Length; i++)
        {
            // …pozycja.
            rank[distinct[i]] = i;
        }

        // Pozycje.
        return [.. signatures.Select(signature => rank[signature])];
    }

    // Ulepszanie kolorów przez sąsiadów (aż przestaną się zmieniać).
    private static int[] Refine(int[] colors, (int From, int To, string Label)[] edges)
    {
        // Liczba klas.
        int classes = colors.Distinct().Count();
        // Powtarzamy…
        while (true)
        {
            // …sygnały wchodzące…
            List<string>[] incoming = [.. colors.Select(_ => new List<string>())];
            // …i wychodzące…
            List<string>[] outgoing = [.. colors.Select(_ => new List<string>())];
            // …dla każdej krawędzi…
            foreach ((int from, int to, string label) in edges)
            {
                // …do celu…
                incoming[to].Add($"{label}{colors[from]}");
                // …ze źródła.
                outgoing[from].Add($"{label}{colors[to]}");
            }

            // Podpis: kolor i sąsiedzi.
            string[] signatures =
            [
                .. colors.Select((color, node) =>
                    $"{color:D6}|{string.Join(",", incoming[node].Order(StringComparer.Ordinal))}|{string.Join(",", outgoing[node].Order(StringComparer.Ordinal))}"),
            ];
            // Nowe kolory.
            int[] next = Rank(signatures);
            // Nowa liczba klas.
            int nextClasses = next.Distinct().Count();
            // Bez zmian…
            if (nextClasses == classes)
            {
                // …koniec.
                return next;
            }

            // Dalej.
            (colors, classes) = (next, nextClasses);
        }
    }

    // Przeszukiwanie: rozbijanie remisów kolorów.
    private static void Search(int[] colors, (int From, int To, string Label)[] edges, string[] labels, ref string? best, ref int budget)
    {
        // Limit wyczerpany…
        if (--budget < 0)
        {
            // …bierzemy co jest…
            best ??= Leaf(colors, edges, labels);
            // …koniec.
            return;
        }

        // Pierwsza grupa z remisem.
        IGrouping<int, int>? tied = Enumerable.Range(0, colors.Length)
            .GroupBy(node => colors[node])
            .OrderBy(group => group.Key)
            .FirstOrDefault(group => group.Count() > 1);
        // Brak remisu…
        if (tied is null)
        {
            // …klucz…
            string key = Leaf(colors, edges, labels);
            // …mniejszy…
            if (best is null || string.CompareOrdinal(key, best) < 0)
            {
                // …najlepszy.
                best = key;
            }

            // Koniec.
            return;
        }

        // Dla każdego elementu z remisu…
        foreach (int node in tied)
        {
            // …wyróżniamy go…
            string[] marked = [.. colors.Select((color, other) => $"{color:D6}{(other == node ? "0" : "1")}")];
            // …i szukamy dalej…
            Search(Refine(Rank(marked), edges), edges, labels, ref best, ref budget);
            // …limit…
            if (budget < 0)
            {
                // …koniec.
                return;
            }
        }
    }

    // All colours are different: the elements and wires in the order of their colours.
    private static string Leaf(int[] colors, (int From, int To, string Label)[] edges, string[] labels)
    {
        // Kolejność elementów.
        int[] order = [.. Enumerable.Range(0, colors.Length).OrderBy(node => colors[node]).ThenBy(node => labels[node], StringComparer.Ordinal)];
        // Pozycje.
        int[] position = new int[colors.Length];
        // Dla każdego…
        for (int i = 0; i < order.Length; i++)
        {
            // …pozycja.
            position[order[i]] = i;
        }

        // Tekst klucza.
        StringBuilder text = new();
        // Etykiety.
        text.Append(string.Join(";", order.Select(node => labels[node])));
        // Separator.
        text.Append('|');
        // Krawędzie, posortowane.
        text.Append(string.Join(";", edges
            .Select(edge => $"{position[edge.From]}>{position[edge.To]}{edge.Label}")
            .Order(StringComparer.Ordinal)));
        // Klucz.
        return text.ToString();
    }
}
