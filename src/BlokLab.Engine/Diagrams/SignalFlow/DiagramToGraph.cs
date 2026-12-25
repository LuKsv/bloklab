// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Converts a block diagram to a signal-flow graph for a selected input and output.</summary>
// Zamiana schematu blokowego na graf przepływu sygnałów; klasa statyczna.
public static class DiagramToGraph
{
    /// <summary>Builds a graph, mapping its nodes and branches back to diagram elements and wires.</summary>
    /// <param name="diagram">Diagram to convert.</param>
    /// <param name="input">Name or identifier of the selected input element.</param>
    /// <param name="output">Name or identifier of the selected output element.</param>
    /// <returns>The graph for <paramref name="diagram"/> with a synthetic sink for <paramref name="output"/>.</returns>
    /// <exception cref="DiagramException">The diagram is invalid or either selected endpoint is missing or has the wrong type.</exception>
    // Buduje graf dla pary wejście–wyjście.
    public static SignalFlowGraph Build(Diagram diagram, string input, string output)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście nie może być null.
        ArgumentNullException.ThrowIfNull(input);
        // Wyjście nie może być null.
        ArgumentNullException.ThrowIfNull(output);

        // Pierwszy błąd schematu…
        Issue? issue = DiagramValidator.Validate(diagram).FirstOrDefault(candidate => candidate.Severity == IssueSeverity.Error);
        // …jest…
        if (issue is not null)
        {
            // …wyjątek.
            throw new DiagramException(issue.Message);
        }

        // Wybrane wejście.
        InputElement selectedInput = ResolveElement<InputElement>(diagram, input, "wejścia");
        // Wybrane wyjście.
        OutputElement selectedOutput = ResolveElement<OutputElement>(diagram, output, "wyjścia");
        // Węzły.
        ImmutableArray<SignalFlowNode>.Builder nodes = ImmutableArray.CreateBuilder<SignalFlowNode>();
        // Gałęzie.
        ImmutableArray<SignalFlowBranch>.Builder branches = ImmutableArray.CreateBuilder<SignalFlowBranch>();

        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …rodzaj węzła…
            SignalFlowNodeKind? kind = element switch
            {
                // …wybrane wejście: źródło…
                InputElement inputElement when inputElement.Id == selectedInput.Id => SignalFlowNodeKind.Source,
                // …blok i sumator: wewnętrzne…
                BlockElement or SumElement => SignalFlowNodeKind.Internal,
                // …inne: brak.
                _ => null,
            };

            // …jest węzłem…
            if (kind is SignalFlowNodeKind nodeKind)
            {
                // …dodajemy.
                nodes.Add(new SignalFlowNode(element.Id, element.Name, nodeKind, element));
            }
        }

        // Ujście.
        SignalFlowNode sink = new($"sink:{selectedOutput.Id}", $"{selectedOutput.Name}*", SignalFlowNodeKind.Sink, selectedOutput);
        // Dodajemy.
        nodes.Add(sink);

        // Dla każdego elementu…
        foreach (Element element in diagram.Elements)
        {
            // …blok…
            if (element is BlockElement block)
            {
                // …źródło sygnału…
                (Element source, ImmutableArray<Wire> wires) = ResolveSignal(diagram, block.Id, 0);
                // …nie inne wejście…
                if (source is not InputElement inputElement || inputElement.Id == selectedInput.Id)
                {
                    // …gałąź ze wzmocnieniem bloku.
                    AddBranch(branches, source.Id, block.Id, Monomial.Of(new Symbol(block.Name)), Sign.Plus, wires, block);
                }
            }
            // …sumator…
            else if (element is SumElement sum)
            {
                // …dla każdego wejścia…
                for (int inputIndex = 0; inputIndex < sum.Inputs.Length; inputIndex++)
                {
                    // …źródło…
                    (Element source, ImmutableArray<Wire> wires) = ResolveSignal(diagram, sum.Id, inputIndex);
                    // …nie inne wejście…
                    if (source is not InputElement inputElement || inputElement.Id == selectedInput.Id)
                    {
                        // …gałąź ze znakiem.
                        AddBranch(branches, source.Id, sum.Id, Monomial.One, sum.Inputs[inputIndex].Sign, wires, sum);
                    }
                }
            }
        }

        // Źródło wyjścia.
        (Element outputSource, ImmutableArray<Wire> outputWires) = ResolveSignal(diagram, selectedOutput.Id, 0);
        // Nie inne wejście…
        if (outputSource is not InputElement outputInput || outputInput.Id == selectedInput.Id)
        {
            // …gałąź do ujścia.
            AddBranch(branches, outputSource.Id, sink.Id, Monomial.One, Sign.Plus, outputWires, selectedOutput);
        }

        // Graf (gałęzie w kolejności przeszukiwania).
        return new SignalFlowGraph(nodes, OrderByDepthFirst(nodes, branches, selectedInput.Id));
    }

    // Element danego rodzaju po nazwie albo id.
    private static T ResolveElement<T>(Diagram diagram, string nameOrId, string kindName)
        where T : Element
    {
        // Element.
        Element? element = diagram.FindByName(nameOrId)
            ?? diagram.Elements.FirstOrDefault(candidate => candidate.Id == nameOrId);
        // Właściwy rodzaj albo błąd.
        return element is T typed
            ? typed
            : throw new DiagramException($"Nie znaleziono elementu {kindName} „{nameOrId}”. Wybierz istniejące {kindName}.");
    }

    // Źródło sygnału na wejściu (przez rozgałęzienia) i przewody po drodze.
    private static (Element Source, ImmutableArray<Wire> Wires) ResolveSignal(Diagram diagram, string elementId, int inputIndex)
    {
        // Przewody wstecz.
        ImmutableArray<Wire>.Builder reverseWires = ImmutableArray.CreateBuilder<Wire>();
        // Przewód do wejścia.
        Wire? wire = diagram.IncomingWire(PortRef.In(elementId, inputIndex));
        // Brak…
        if (wire is null)
        {
            // …błąd.
            throw new DiagramException("Każde użyte wejście elementu musi mieć podłączony sygnał.");
        }

        // Odwiedzone rozgałęzienia.
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        // Powtarzamy…
        while (true)
        {
            // …przewód…
            reverseWires.Add(wire);
            // …źródło…
            Element source = diagram.Elements.First(element => element.Id == wire.From.ElementId);
            // …nie rozgałęzienie…
            if (source is not BranchElement branch)
            {
                // …wynik.
                return (source, [.. reverseWires.ToImmutable().Reverse()]);
            }

            // …drugi raz: cykl…
            if (!visitedBranches.Add(branch.Id))
            {
                // …błąd.
                throw new DiagramException("Nie można zbudować grafu: węzły zaczepowe tworzą zamknięty łańcuch.");
            }

            // …przewód do rozgałęzienia.
            wire = diagram.IncomingWire(PortRef.In(branch.Id))
                ?? throw new DiagramException("Rozgałęzienie musi mieć podłączone wejście.");
        }
    }

    // Dodaje gałąź.
    private static void AddBranch(
        ImmutableArray<SignalFlowBranch>.Builder branches,
        string fromNodeId,
        string toNodeId,
        Monomial gain,
        Sign sign,
        ImmutableArray<Wire> wires,
        Element diagramElement)
    {
        // Id.
        string branchId = $"b{branches.Count + 1}";
        // Gałąź.
        branches.Add(new SignalFlowBranch(branchId, fromNodeId, toNodeId, gain, sign, wires, diagramElement));
    }

    // Gałęzie w kolejności przeszukiwania w głąb od wejścia (stała kolejność).
    private static ImmutableArray<SignalFlowBranch> OrderByDepthFirst(
        ImmutableArray<SignalFlowNode>.Builder nodes,
        ImmutableArray<SignalFlowBranch>.Builder branches,
        string inputNodeId)
    {
        // Kolejność węzłów.
        Dictionary<string, int> nodeOrder = nodes
            .Select((node, index) => (node.Id, index))
            .ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        // Gałęzie wychodzące, posortowane.
        Dictionary<string, List<SignalFlowBranch>> outgoing = branches
            .GroupBy(branch => branch.FromNodeId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(branch => nodeOrder[branch.ToNodeId])
                .ThenBy(branch => branch.Id, StringComparer.Ordinal)
                .ToList(), StringComparer.Ordinal);
        // Odwiedzone węzły.
        HashSet<string> visitedNodes = new(StringComparer.Ordinal);
        // Odwiedzone gałęzie.
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        // Wynik.
        ImmutableArray<SignalFlowBranch>.Builder ordered = ImmutableArray.CreateBuilder<SignalFlowBranch>(branches.Count);

        // Funkcja lokalna: odwiedza węzeł.
        void Visit(string nodeId)
        {
            // Odwiedzony albo bez gałęzi…
            if (!visitedNodes.Add(nodeId) || !outgoing.TryGetValue(nodeId, out List<SignalFlowBranch>? adjacent))
            {
                // …koniec.
                return;
            }

            // Dla każdej gałęzi…
            foreach (SignalFlowBranch branch in adjacent)
            {
                // …nowa…
                if (visitedBranches.Add(branch.Id))
                {
                    // …dodajemy…
                    ordered.Add(branch);
                    // …dalej.
                    Visit(branch.ToNodeId);
                }
            }
        }

        // Od wejścia.
        Visit(inputNodeId);
        // Pozostałe gałęzie…
        foreach (SignalFlowBranch branch in branches)
        {
            // …nowe…
            if (visitedBranches.Add(branch.Id))
            {
                // …dodajemy.
                ordered.Add(branch);
            }
        }

        // Wynik.
        return ordered.ToImmutable();
    }
}
