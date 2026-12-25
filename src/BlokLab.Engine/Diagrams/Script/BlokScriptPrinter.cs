// Kolekcje niezmienne; potem przestrzeń nazw modelu schematu.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Writes diagrams as deterministic canonical BlokScript.</summary>
// Zapis schematu jako tekst BlokScript; klasa statyczna.
public static class BlokScriptPrinter
{
    /// <summary>Prints declarations, main paths, remaining connection chains, values and expected transfers deterministically.</summary>
    // Zapis z położeniami.
    public static string Print(Diagram diagram) => Print(diagram, includePositions: true);

    /// <summary>Prints the diagram; without positions the <c>@Name x,y</c> lines are left out (for a readable text view).</summary>
    /// <param name="diagram">Diagram to print.</param>
    /// <param name="includePositions">Whether to append element positions and orientations.</param>
    // Zapis (z położeniami albo bez).
    public static string Print(Diagram diagram, bool includePositions)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Linie.
        List<string> lines = [];
        // Jest tytuł…
        if (!string.IsNullOrWhiteSpace(diagram.Title))
        {
            // …linia tytułu.
            lines.Add($"tytuł: {diagram.Title.Trim()}");
        }

        // Wejścia.
        AddDeclaration("wejścia", diagram.Elements.OfType<InputElement>().Select(element => element.Name));
        // Wyjścia.
        AddDeclaration("wyjścia", diagram.Elements.OfType<OutputElement>().Select(element => element.Name));
        // Sumatory.
        AddDeclaration("sumatory", diagram.Elements.OfType<SumElement>().Select(element => element.Name));
        // Węzły.
        AddDeclaration("węzły", diagram.Elements.OfType<BranchElement>().Select(element => element.Name));
        // Bloki.
        AddDeclaration("bloki", diagram.Elements.OfType<BlockElement>().Select(element => element.Name));

        // Elementy po id.
        Dictionary<string, Element> elementsById = diagram.Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        // Zapisane przewody.
        HashSet<string> printedWireIds = new(StringComparer.Ordinal);
        // Łańcuchy przewodów.
        List<List<Wire>> chains = [];
        // Dla każdego wyjścia…
        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>().OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            // …ścieżka główna…
            ImmutableArray<Wire> path = FindMainPath(diagram, elementsById, output);
            // …łańcuch…
            List<Wire> chain = [];
            // …dla każdego przewodu…
            foreach (Wire wire in path)
            {
                // …już zapisany…
                if (!printedWireIds.Add(wire.Id))
                {
                    // …kończymy łańcuch…
                    AddPending(chain);
                    // …nowy…
                    chain = [];
                    // …dalej.
                    continue;
                }

                // …dodajemy.
                chain.Add(wire);
            }

            // …ostatni łańcuch.
            AddPending(chain);
        }

        // Pozostałe przewody.
        List<Wire> remaining = [.. diagram.Wires.Where(wire => !printedWireIds.Contains(wire.Id))];
        // Dopóki są…
        while (remaining.Count > 0)
        {
            // …początek…
            Wire start = FindRemainingStart(remaining, elementsById);
            // …łańcuch…
            List<Wire> chain = [];
            // …bieżący…
            Wire current = start;
            // …powtarzamy…
            while (true)
            {
                // …dodajemy…
                chain.Add(current);
                // …usuwamy…
                remaining.Remove(current);
                // …cel…
                Element target = elementsById[current.To.ElementId];
                // …dalsze przewody…
                Wire[] next = [.. remaining.Where(wire => wire.From.ElementId == target.Id)];
                // …nie jeden…
                if (next.Length != 1)
                {
                    // …koniec…
                    break;
                }

                // …następny.
                current = next[0];
            }

            // …dodajemy łańcuch.
            AddPending(chain);
        }

        // Łańcuchy w kolejności wejść sumatorów…
        foreach (List<Wire> chain in OrderBySumInputIndex(chains, elementsById))
        {
            // …zapisujemy.
            AddChain(chain);
        }

        // Dla każdego bloku z wartością…
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null).OrderBy(block => block.Name, StringComparer.Ordinal))
        {
            // …linia wartości.
            lines.Add($"{block.Name} = {block.Value}");
        }

        // Dla każdego parametru…
        foreach ((string name, string expression) in diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            // …linia wartości.
            lines.Add($"{name} = {expression}");
        }

        // Dla każdego oczekiwania…
        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            // …linia oczekiwań.
            lines.Add($"oczekiwane {expectation.OutputName}/{expectation.InputName} = {expectation.Expression}");
        }

        // Czy zapisać położenia.
        bool hasLayout = includePositions && diagram.Elements.Any(element => element.Position != default || OrientationOf(element) != Orientation.Right || element is BlockElement { Size: not BlockSize.Normal });
        // Tak…
        if (hasLayout)
        {
            // …dla każdego elementu…
            foreach (Element element in diagram.Elements.OrderBy(item => item.Name, StringComparer.Ordinal))
            {
                // …obrót…
                string orientation = OrientationOf(element) switch
                {
                    // …w prawo: nic…
                    Orientation.Right => "",
                    // …w lewo…
                    Orientation.Left => " odwrócony",
                    // …w górę…
                    Orientation.Up => " góra",
                    // …w dół…
                    Orientation.Down => " dół",
                    // …nieznany: błąd…
                    _ => throw new ArgumentOutOfRangeException(nameof(diagram), "Orientacja elementu jest nieobsługiwana."),
                };
                // …rozmiar…
                string size = element is BlockElement { Size: not BlockSize.Normal } sized ? (sized.Size == BlockSize.Small ? " mały" : " duży") : "";
                // …linia położenia.
                lines.Add($"@{element.Name} {element.Position.X},{element.Position.Y}{orientation}{size}");
            }
        }

        // Tekst.
        return string.Join('\n', lines);

        // Funkcja lokalna: dodaje niepusty łańcuch.
        void AddPending(List<Wire> chain)
        {
            // Niepusty…
            if (chain.Count > 0)
            {
                // …dodajemy.
                chains.Add(chain);
            }
        }

        // Funkcja lokalna: zapisuje łańcuch jako „A -> B -> +S”.
        void AddChain(List<Wire> chain)
        {
            // Pusty…
            if (chain.Count == 0)
            {
                // …nic.
                return;
            }

            // Pierwszy element.
            List<string> parts = [elementsById[chain[0].From.ElementId].Name];
            // Dla każdego przewodu…
            foreach (Wire wire in chain)
            {
                // …cel…
                Element target = elementsById[wire.To.ElementId];
                // …znak przy sumatorze…
                string sign = target is SumElement sum
                    ? sum.Inputs[wire.To.Index].Sign == Sign.Minus ? "-" : "+"
                    : "";
                // …dodajemy.
                parts.Add(sign + target.Name);
            }

            // Linia.
            lines.Add(string.Join(" -> ", parts));
        }

        // Funkcja lokalna: linia deklaracji.
        void AddDeclaration(string keyword, IEnumerable<string> names)
        {
            // Posortowane nazwy.
            string[] declared = [.. names.Order(StringComparer.Ordinal)];
            // Są…
            if (declared.Length > 0)
            {
                // …linia.
                lines.Add($"{keyword}: {string.Join(", ", declared)}");
            }
        }
    }

    // Najkrótsza ścieżka od wejścia do wyjścia (deterministyczna).
    private static ImmutableArray<Wire> FindMainPath(
        Diagram diagram,
        Dictionary<string, Element> elementsById,
        OutputElement output)
    {
        // Dla każdego wejścia…
        foreach (InputElement input in diagram.Elements.OfType<InputElement>().OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            // …kolejka priorytetowa…
            PriorityQueue<string, (int Distance, int SumPortOrder, int Sequence)> pending = new();
            // …najlepsze priorytety…
            Dictionary<string, (int Distance, int SumPortOrder)> bestPriority = new(StringComparer.Ordinal)
            {
                // Wejście: odległość 0.
                [input.Id] = (0, 0),
            };
            // …poprzednicy…
            Dictionary<string, (string PreviousId, Wire Wire)> previous = new(StringComparer.Ordinal);
            // …licznik…
            int sequence = 0;
            // …start.
            pending.Enqueue(input.Id, (0, 0, sequence++));

            // …dopóki kolejka niepusta…
            while (pending.TryDequeue(out string? currentId, out (int Distance, int SumPortOrder, int Sequence) priority))
            {
                // …nieaktualny…
                if (bestPriority[currentId] != (priority.Distance, priority.SumPortOrder))
                {
                    // …pomijamy.
                    continue;
                }

                // …wyjście…
                if (currentId == output.Id)
                {
                    // …ścieżka…
                    List<Wire> path = [];
                    // …od wyjścia…
                    string targetId = output.Id;
                    // …wstecz…
                    while (targetId != input.Id)
                    {
                        // …poprzednik…
                        (string previousId, Wire wire) = previous[targetId];
                        // …przewód…
                        path.Add(wire);
                        // …dalej.
                        targetId = previousId;
                    }

                    // …od wejścia…
                    path.Reverse();
                    // …ścieżka.
                    return [.. path];
                }

                // …inne wyjście…
                if (elementsById[currentId] is OutputElement)
                {
                    // …pomijamy.
                    continue;
                }

                // …dla każdego przewodu z elementu…
                foreach (Wire wire in diagram.OutgoingWires(PortRef.Out(currentId))
                    .OrderBy(candidate => elementsById[candidate.To.ElementId].Name, StringComparer.Ordinal)
                    .ThenBy(candidate => candidate.To.Index))
                {
                    // …cel…
                    Element target = elementsById[wire.To.ElementId];
                    // …odległość…
                    int distance = priority.Distance + 1;
                    // …kolejność wejść…
                    int sumPortOrder = priority.SumPortOrder + (target is SumElement ? wire.To.Index : 0);
                    // …lepszy…
                    if (!bestPriority.TryGetValue(target.Id, out (int Distance, int SumPortOrder) best)
                        || (distance, sumPortOrder).CompareTo(best) < 0)
                    {
                        // …zapamiętujemy…
                        bestPriority[target.Id] = (distance, sumPortOrder);
                        // …poprzednik…
                        previous[target.Id] = (currentId, wire);
                        // …do kolejki.
                        pending.Enqueue(target.Id, (distance, sumPortOrder, sequence++));
                    }
                }
            }
        }

        // Brak ścieżki.
        return [];
    }

    /// <summary>
    /// Reorders chains, splitting them when needed, so that wires into each summing junction are printed in input-index order.
    /// The parser numbers sum inputs by order of appearance, so this keeps <c>Parse(Print(d))</c> structurally equal to <c>d</c>.
    /// Chains that already respect the order are returned unchanged.
    /// </summary>
    // Układa łańcuchy tak, by wejścia sumatorów szły po kolei.
    private static List<List<Wire>> OrderBySumInputIndex(List<List<Wire>> chains, Dictionary<string, Element> elementsById)
    {
        // Kopie łańcuchów.
        List<List<Wire>> pending = [.. chains.Select(chain => new List<Wire>(chain))];
        // Następne wejście każdego sumatora.
        Dictionary<string, int> nextSumInput = new(StringComparer.Ordinal);
        // Wynik.
        List<List<Wire>> ordered = [];
        // Dopóki są łańcuchy…
        while (pending.Count > 0)
        {
            // …gotowy…
            int chainIndex = pending.FindIndex(chain => IsReady(chain[0]));
            // …brak…
            if (chainIndex < 0)
            {
                // Every chain starts with a wire that must wait; split off the first ready wire found inside a chain.
                chainIndex = pending.FindIndex(chain => chain.Exists(IsReady));
                // …brak…
                if (chainIndex < 0)
                {
                    // A sum input without a wire (an unfinished diagram) leaves a gap; skip past it.
                    Wire head = pending[0][0];
                    // …pomijamy lukę…
                    nextSumInput[head.To.ElementId] = head.To.Index;
                    // …dalej.
                    continue;
                }

                // …łańcuch do podziału…
                List<Wire> blocked = pending[chainIndex];
                // …miejsce…
                int splitAt = blocked.FindIndex(IsReady);
                // …druga część…
                pending.Insert(chainIndex + 1, blocked[splitAt..]);
                // …pierwsza część…
                pending[chainIndex] = blocked[..splitAt];
                // …druga.
                chainIndex++;
            }

            // …źródło…
            List<Wire> source = pending[chainIndex];
            // …zapisane…
            List<Wire> emitted = [];
            // …dopóki gotowe…
            while (source.Count > 0 && IsReady(source[0]))
            {
                // …przewód…
                Wire wire = source[0];
                // …usuwamy…
                source.RemoveAt(0);
                // …dodajemy…
                emitted.Add(wire);
                // …do sumatora…
                if (elementsById[wire.To.ElementId] is SumElement)
                {
                    // …następne wejście.
                    nextSumInput[wire.To.ElementId] = wire.To.Index + 1;
                }
            }

            // …dodajemy…
            ordered.Add(emitted);
            // …pusty…
            if (source.Count == 0)
            {
                // …usuwamy.
                pending.RemoveAt(chainIndex);
            }
        }

        // Wynik.
        return ordered;

        // Funkcja lokalna: czy przewód może być teraz zapisany.
        bool IsReady(Wire wire) =>
            elementsById[wire.To.ElementId] is not SumElement
            || wire.To.Index == nextSumInput.GetValueOrDefault(wire.To.ElementId);
    }

    // Początek pozostałego łańcucha.
    private static Wire FindRemainingStart(List<Wire> remaining, Dictionary<string, Element> elementsById)
    {
        // Elementy z wejściem.
        HashSet<string> sourcesWithIncoming = remaining.Select(wire => wire.To.ElementId).ToHashSet(StringComparer.Ordinal);
        // Najlepszy początek.
        return remaining
            .OrderBy(wire => sourcesWithIncoming.Contains(wire.From.ElementId) ? 1 : 0)
            .ThenBy(wire => SourcePriority(elementsById[wire.From.ElementId]))
            .ThenBy(wire => elementsById[wire.From.ElementId].Name, StringComparer.Ordinal)
            .ThenBy(wire => elementsById[wire.To.ElementId].Name, StringComparer.Ordinal)
            .ThenBy(wire => wire.From.Index)
            .ThenBy(wire => wire.To.Index)
            .First();
    }

    // Kolejność źródeł.
    private static int SourcePriority(Element source) => source switch
    {
        // Wejście.
        InputElement => 0,
        // Rozgałęzienie.
        BranchElement => 1,
        // Blok.
        BlockElement => 2,
        // Sumator.
        SumElement => 3,
        // Inne.
        _ => 4,
    };

    // Obrót elementu.
    private static Orientation OrientationOf(Element element) => element switch
    {
        // Blok.
        BlockElement block => block.Orientation,
        // Sumator.
        SumElement sum => sum.Orientation,
        // Inne.
        _ => Orientation.Right,
    };
}
