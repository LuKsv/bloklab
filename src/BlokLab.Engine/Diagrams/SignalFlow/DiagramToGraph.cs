using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Converts a block diagram to a signal-flow graph for a selected input and output.</summary>
public static class DiagramToGraph
{
    /// <summary>Builds a graph, mapping its nodes and branches back to diagram elements and wires.</summary>
    /// <param name="diagram">Diagram to convert.</param>
    /// <param name="input">Name or identifier of the selected input element.</param>
    /// <param name="output">Name or identifier of the selected output element.</param>
    /// <returns>The graph for <paramref name="diagram"/> with a synthetic sink for <paramref name="output"/>.</returns>
    /// <exception cref="DiagramException">The diagram is invalid or either selected endpoint is missing or has the wrong type.</exception>
    public static SignalFlowGraph Build(Diagram diagram, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        Issue? issue = DiagramValidator.Validate(diagram).FirstOrDefault(candidate => candidate.Severity == IssueSeverity.Error);
        if (issue is not null)
        {
            throw new DiagramException(issue.Message);
        }

        InputElement selectedInput = ResolveElement<InputElement>(diagram, input, "wejścia");
        OutputElement selectedOutput = ResolveElement<OutputElement>(diagram, output, "wyjścia");
        ImmutableArray<SignalFlowNode>.Builder nodes = ImmutableArray.CreateBuilder<SignalFlowNode>();
        ImmutableArray<SignalFlowBranch>.Builder branches = ImmutableArray.CreateBuilder<SignalFlowBranch>();

        foreach (Element element in diagram.Elements)
        {
            SignalFlowNodeKind? kind = element switch
            {
                InputElement inputElement when inputElement.Id == selectedInput.Id => SignalFlowNodeKind.Source,
                BlockElement or SumElement => SignalFlowNodeKind.Internal,
                _ => null,
            };

            if (kind is SignalFlowNodeKind nodeKind)
            {
                nodes.Add(new SignalFlowNode(element.Id, element.Name, nodeKind, element));
            }
        }

        SignalFlowNode sink = new($"sink:{selectedOutput.Id}", $"{selectedOutput.Name}*", SignalFlowNodeKind.Sink, selectedOutput);
        nodes.Add(sink);

        foreach (Element element in diagram.Elements)
        {
            if (element is BlockElement block)
            {
                (Element source, ImmutableArray<Wire> wires) = ResolveSignal(diagram, block.Id, 0);
                if (source is not InputElement inputElement || inputElement.Id == selectedInput.Id)
                {
                    AddBranch(branches, source.Id, block.Id, Monomial.Of(new Symbol(block.Name)), Sign.Plus, wires, block);
                }
            }
            else if (element is SumElement sum)
            {
                for (int inputIndex = 0; inputIndex < sum.Inputs.Length; inputIndex++)
                {
                    (Element source, ImmutableArray<Wire> wires) = ResolveSignal(diagram, sum.Id, inputIndex);
                    if (source is not InputElement inputElement || inputElement.Id == selectedInput.Id)
                    {
                        AddBranch(branches, source.Id, sum.Id, Monomial.One, sum.Inputs[inputIndex].Sign, wires, sum);
                    }
                }
            }
        }

        (Element outputSource, ImmutableArray<Wire> outputWires) = ResolveSignal(diagram, selectedOutput.Id, 0);
        if (outputSource is not InputElement outputInput || outputInput.Id == selectedInput.Id)
        {
            AddBranch(branches, outputSource.Id, sink.Id, Monomial.One, Sign.Plus, outputWires, selectedOutput);
        }

        return new SignalFlowGraph(nodes, OrderByDepthFirst(nodes, branches, selectedInput.Id));
    }

    private static T ResolveElement<T>(Diagram diagram, string nameOrId, string kindName)
        where T : Element
    {
        Element? element = diagram.FindByName(nameOrId)
            ?? diagram.Elements.FirstOrDefault(candidate => candidate.Id == nameOrId);
        return element is T typed
            ? typed
            : throw new DiagramException($"Nie znaleziono elementu {kindName} „{nameOrId}”. Wybierz istniejące {kindName}.");
    }

    private static (Element Source, ImmutableArray<Wire> Wires) ResolveSignal(Diagram diagram, string elementId, int inputIndex)
    {
        ImmutableArray<Wire>.Builder reverseWires = ImmutableArray.CreateBuilder<Wire>();
        Wire? wire = diagram.IncomingWire(PortRef.In(elementId, inputIndex));
        if (wire is null)
        {
            throw new DiagramException("Każde użyte wejście elementu musi mieć podłączony sygnał.");
        }

        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        while (true)
        {
            reverseWires.Add(wire);
            Element source = diagram.Elements.First(element => element.Id == wire.From.ElementId);
            if (source is not BranchElement branch)
            {
                return (source, [.. reverseWires.ToImmutable().Reverse()]);
            }

            if (!visitedBranches.Add(branch.Id))
            {
                throw new DiagramException("Nie można zbudować grafu: węzły zaczepowe tworzą zamknięty łańcuch.");
            }

            wire = diagram.IncomingWire(PortRef.In(branch.Id))
                ?? throw new DiagramException("Rozgałęzienie musi mieć podłączone wejście.");
        }
    }

    private static void AddBranch(
        ImmutableArray<SignalFlowBranch>.Builder branches,
        string fromNodeId,
        string toNodeId,
        Monomial gain,
        Sign sign,
        ImmutableArray<Wire> wires,
        Element diagramElement)
    {
        string branchId = $"b{branches.Count + 1}";
        branches.Add(new SignalFlowBranch(branchId, fromNodeId, toNodeId, gain, sign, wires, diagramElement));
    }

    private static ImmutableArray<SignalFlowBranch> OrderByDepthFirst(
        ImmutableArray<SignalFlowNode>.Builder nodes,
        ImmutableArray<SignalFlowBranch>.Builder branches,
        string inputNodeId)
    {
        Dictionary<string, int> nodeOrder = nodes
            .Select((node, index) => (node.Id, index))
            .ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        Dictionary<string, List<SignalFlowBranch>> outgoing = branches
            .GroupBy(branch => branch.FromNodeId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(branch => nodeOrder[branch.ToNodeId])
                .ThenBy(branch => branch.Id, StringComparer.Ordinal)
                .ToList(), StringComparer.Ordinal);
        HashSet<string> visitedNodes = new(StringComparer.Ordinal);
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        ImmutableArray<SignalFlowBranch>.Builder ordered = ImmutableArray.CreateBuilder<SignalFlowBranch>(branches.Count);

        void Visit(string nodeId)
        {
            if (!visitedNodes.Add(nodeId) || !outgoing.TryGetValue(nodeId, out List<SignalFlowBranch>? adjacent))
            {
                return;
            }

            foreach (SignalFlowBranch branch in adjacent)
            {
                if (visitedBranches.Add(branch.Id))
                {
                    ordered.Add(branch);
                    Visit(branch.ToNodeId);
                }
            }
        }

        Visit(inputNodeId);
        foreach (SignalFlowBranch branch in branches)
        {
            if (visitedBranches.Add(branch.Id))
            {
                ordered.Add(branch);
            }
        }

        return ordered.ToImmutable();
    }
}
