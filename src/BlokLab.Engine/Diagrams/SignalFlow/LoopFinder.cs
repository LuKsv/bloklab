// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds every simple directed cycle using Johnson's algorithm.</summary>
// Szukanie wszystkich pętli grafu (algorytm Johnsona); klasa statyczna.
public static class LoopFinder
{
    /// <summary>Finds simple cycles once each in stable graph order.</summary>
    /// <param name="graph">Graph to search.</param>
    /// <param name="maxLoops">Maximum number of loops to return.</param>
    /// <returns>Simple cycles in Johnson traversal order.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLoops"/> is not positive.</exception>
    /// <exception cref="DiagramException">The loop limit is exceeded.</exception>
    // Zwraca pętle, najwyżej maxLoops.
    public static ImmutableArray<SignalFlowLoop> Find(SignalFlowGraph graph, int maxLoops = 10_000)
    {
        // Graf nie może być null.
        ArgumentNullException.ThrowIfNull(graph);
        // Limit musi być dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLoops);

        // Numer każdego węzła (stała kolejność).
        Dictionary<string, int> nodeOrder = graph.Nodes
            .Select((node, index) => (node.Id, index))
            .ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        // Wynik.
        ImmutableArray<SignalFlowLoop>.Builder loops = ImmutableArray.CreateBuilder<SignalFlowLoop>();
        // Najmniejszy numer węzła, od którego szukamy.
        int minimumNodeIndex = 0;

        // Dopóki są węzły…
        while (minimumNodeIndex < graph.Nodes.Length)
        {
            // …silnie spójna składowa z cyklem…
            List<string>? component = FindCyclicComponent(graph, nodeOrder, minimumNodeIndex);
            // …brak…
            if (component is null)
            {
                // …koniec.
                break;
            }

            // Węzeł startowy: najmniejszy numer w składowej.
            string start = component.MinBy(nodeId => nodeOrder[nodeId])!;
            // Węzły składowej.
            HashSet<string> componentNodes = component.ToHashSet(StringComparer.Ordinal);
            // Zablokowane węzły.
            HashSet<string> blocked = new(StringComparer.Ordinal);
            // Kto czeka na odblokowanie węzła (lista)…
            Dictionary<string, List<string>> blockedBy = component.ToDictionary(
                nodeId => nodeId,
                _ => new List<string>(),
                StringComparer.Ordinal);
            // …i ten sam zbiór (szybkie sprawdzanie).
            Dictionary<string, HashSet<string>> blockedBySet = component.ToDictionary(
                nodeId => nodeId,
                _ => new HashSet<string>(StringComparer.Ordinal),
                StringComparer.Ordinal);
            // Stos węzłów bieżącej drogi.
            List<string> nodeStack = [];
            // Stos gałęzi.
            List<SignalFlowBranch> branchStack = [];

            // Szukamy pętli przez start.
            _ = Circuit(start, Monomial.One, Sign.Plus);
            // Następny start.
            minimumNodeIndex = nodeOrder[start] + 1;

            // Funkcja lokalna: przedłuża drogę z węzła; zwraca, czy znalazła cykl.
            bool Circuit(string currentNodeId, Monomial gain, Sign sign)
            {
                // Na razie bez cyklu.
                bool foundCycle = false;
                // Węzeł na stos.
                nodeStack.Add(currentNodeId);
                // Blokujemy go.
                blocked.Add(currentNodeId);

                // Dla każdej gałęzi wychodzącej…
                foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                {
                    // …poza składową…
                    if (!componentNodes.Contains(branch.ToNodeId))
                    {
                        // …pomijamy.
                        continue;
                    }

                    // …wraca do startu: pętla…
                    if (branch.ToNodeId == start)
                    {
                        // …limit osiągnięty…
                        if (loops.Count == maxLoops)
                        {
                            // …błąd z radą.
                            throw new DiagramException($"Liczba pętli przekroczyła limit {maxLoops}. Ogranicz liczbę elementów i sprzężeń w schemacie.");
                        }

                        // …dodajemy pętlę ze wzmocnieniem i znakiem…
                        loops.Add(new SignalFlowLoop(
                            [.. nodeStack],
                            [.. branchStack, branch],
                            gain * branch.Gain,
                            Multiply(sign, branch.Sign)));
                        // …znaleziono.
                        foundCycle = true;
                    }
                    // …niezablokowany węzeł…
                    else if (!blocked.Contains(branch.ToNodeId))
                    {
                        // …gałąź na stos…
                        branchStack.Add(branch);
                        // …idziemy dalej…
                        if (Circuit(branch.ToNodeId, gain * branch.Gain, Multiply(sign, branch.Sign)))
                        {
                            // …znaleziono.
                            foundCycle = true;
                        }

                        // …zdejmujemy gałąź.
                        branchStack.RemoveAt(branchStack.Count - 1);
                    }
                }

                // Był cykl…
                if (foundCycle)
                {
                    // …odblokowujemy węzeł.
                    Unblock(currentNodeId);
                }
                // Nie było…
                else
                {
                    // …dla każdego następnika…
                    foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                    {
                        // …w składowej i jeszcze nie zapisany…
                        if (componentNodes.Contains(branch.ToNodeId)
                            && blockedBySet[branch.ToNodeId].Add(currentNodeId))
                        {
                            // …zapamiętujemy zależność.
                            blockedBy[branch.ToNodeId].Add(currentNodeId);
                        }
                    }
                }

                // Zdejmujemy węzeł.
                nodeStack.RemoveAt(nodeStack.Count - 1);
                // Wynik.
                return foundCycle;
            }

            // Funkcja lokalna: odblokowuje węzeł i zależne od niego.
            void Unblock(string nodeId)
            {
                // Nie był zablokowany…
                if (!blocked.Remove(nodeId))
                {
                    // …koniec.
                    return;
                }

                // Dla każdego zależnego…
                foreach (string dependent in blockedBy[nodeId])
                {
                    // …usuwamy ze zbioru…
                    blockedBySet[nodeId].Remove(dependent);
                    // …odblokowujemy.
                    Unblock(dependent);
                }

                // Czyścimy listę.
                blockedBy[nodeId].Clear();
            }
        }

        // Wszystkie pętle.
        return loops.ToImmutable();
    }

    // Pierwsza silnie spójna składowa z cyklem (algorytm Kosaraju) albo null.
    private static List<string>? FindCyclicComponent(
        SignalFlowGraph graph,
        Dictionary<string, int> nodeOrder,
        int minimumNodeIndex)
    {
        // Odwiedzone.
        HashSet<string> visited = new(StringComparer.Ordinal);
        // Kolejność zakończenia.
        List<string> finished = [];

        // Funkcja lokalna: przeszukiwanie w przód.
        void VisitForward(string nodeId)
        {
            // Odwiedzony.
            visited.Add(nodeId);
            // Dla każdej gałęzi…
            foreach (SignalFlowBranch branch in graph.OutgoingBranches(nodeId))
            {
                // …nieodwiedzony i w zakresie…
                if (nodeOrder[branch.ToNodeId] >= minimumNodeIndex && visited.Add(branch.ToNodeId))
                {
                    // …dalej.
                    VisitForward(branch.ToNodeId);
                }
            }

            // Zakończony.
            finished.Add(nodeId);
        }

        // Dla każdego węzła…
        foreach (SignalFlowNode node in graph.Nodes)
        {
            // …w zakresie i nieodwiedzony…
            if (nodeOrder[node.Id] >= minimumNodeIndex && visited.Add(node.Id))
            {
                // …przeszukujemy.
                VisitForward(node.Id);
            }
        }

        // Drugi przebieg od nowa.
        visited.Clear();
        // Składowe.
        List<List<string>> components = [];
        // Od ostatnio zakończonego…
        for (int index = finished.Count - 1; index >= 0; index--)
        {
            // …węzeł…
            string first = finished[index];
            // …już w składowej…
            if (!visited.Add(first))
            {
                // …pomijamy.
                continue;
            }

            // Nowa składowa.
            List<string> component = [];
            // Stos.
            Stack<string> pending = new();
            // Startujemy.
            pending.Push(first);
            // Dopóki stos niepusty…
            while (pending.TryPop(out string? current))
            {
                // …do składowej…
                component.Add(current);
                // …dla każdej gałęzi wchodzącej…
                foreach (SignalFlowBranch branch in graph.IncomingBranches(current))
                {
                    // …nieodwiedzony i w zakresie…
                    if (nodeOrder[branch.FromNodeId] >= minimumNodeIndex && visited.Add(branch.FromNodeId))
                    {
                        // …na stos.
                        pending.Push(branch.FromNodeId);
                    }
                }
            }

            // Dodajemy składową.
            components.Add(component);
        }

        // Pierwsza składowa z cyklem (więcej węzłów albo pętla własna).
        return components
            .Where(component => component.Count > 1 || graph.OutgoingBranches(component[0]).Any(branch => branch.ToNodeId == component[0]))
            .OrderBy(component => component.Min(nodeId => nodeOrder[nodeId]))
            .FirstOrDefault();
    }

    // Iloczyn znaków.
    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
