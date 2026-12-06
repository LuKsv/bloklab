using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds signal equations by tracing diagram inputs through branches and blocks.</summary>
public sealed record SignalEquations(ImmutableArray<SignalEquation> Equations)
{
    /// <summary>Creates equations for every sum and output in stable main-path order.</summary>
    /// <param name="diagram">Diagram to convert.</param>
    /// <returns>Signal equations in presentation order.</returns>
    /// <exception cref="DiagramException">The diagram is invalid or a required signal source cannot be found.</exception>
    public static SignalEquations Build(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        Issue? issue = DiagramValidator.Validate(diagram).FirstOrDefault(candidate => candidate.Severity == IssueSeverity.Error);
        if (issue is not null)
        {
            throw new DiagramException(issue.Message);
        }

        ImmutableArray<SumElement> sums = OrderSumsOnMainPath(diagram);
        Dictionary<string, OutputElement> outputsBySource = FindRepresentativeOutputs(diagram);
        Dictionary<string, string> sumNames = AssignSumNames(diagram, sums, outputsBySource);
        ImmutableArray<SignalEquation>.Builder equations = ImmutableArray.CreateBuilder<SignalEquation>();

        foreach (SumElement sum in sums)
        {
            ImmutableArray<SignalTerm>.Builder terms = ImmutableArray.CreateBuilder<SignalTerm>(sum.Inputs.Length);
            for (int inputIndex = 0; inputIndex < sum.Inputs.Length; inputIndex++)
            {
                terms.Add(TraceInput(diagram, sum.Id, inputIndex, sumNames, outputsBySource, tracedOutputId: null, sum.Inputs[inputIndex].Sign));
            }

            equations.Add(new SignalEquation(sumNames[sum.Id], sum.Id, terms.ToImmutable()));
        }

        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
        {
            SignalTerm term = TraceInput(diagram, output.Id, 0, sumNames, outputsBySource, output.Id, Sign.Plus);
            if (term.SourceElementId is not null
                && sumNames.TryGetValue(term.SourceElementId, out string? sumName)
                && term.Gain.IsOne
                && sumName == output.Name)
            {
                continue;
            }

            equations.Add(new SignalEquation(output.Name, output.Id, [term]));
        }

        return new SignalEquations(equations.ToImmutable());
    }

    private static ImmutableArray<SumElement> OrderSumsOnMainPath(Diagram diagram)
    {
        ImmutableArray<SumElement> sums = [.. diagram.Elements.OfType<SumElement>()];
        if (sums.Length < 2
            || diagram.Elements.OfType<InputElement>().FirstOrDefault() is not InputElement input
            || diagram.Elements.OfType<OutputElement>().FirstOrDefault() is not OutputElement output)
        {
            return sums;
        }

        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Name, output.Name);
        SignalFlowNode source = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Source);
        SignalFlowNode sink = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Sink);
        List<string> path = [];
        HashSet<string> visited = new(StringComparer.Ordinal);
        if (!FindFirstPath(graph, source.Id, sink.Id, visited, path))
        {
            return sums;
        }

        Dictionary<string, SumElement> byId = sums.ToDictionary(sum => sum.Id, StringComparer.Ordinal);
        ImmutableArray<SumElement>.Builder ordered = ImmutableArray.CreateBuilder<SumElement>(sums.Length);
        HashSet<string> added = new(StringComparer.Ordinal);
        foreach (string nodeId in path)
        {
            if (byId.TryGetValue(nodeId, out SumElement? sum) && added.Add(sum.Id))
            {
                ordered.Add(sum);
            }
        }

        foreach (SumElement sum in sums)
        {
            if (added.Add(sum.Id))
            {
                ordered.Add(sum);
            }
        }

        return ordered.ToImmutable();
    }

    private static bool FindFirstPath(
        SignalFlowGraph graph,
        string currentNodeId,
        string destinationNodeId,
        HashSet<string> visited,
        List<string> path)
    {
        if (!visited.Add(currentNodeId))
        {
            return false;
        }

        path.Add(currentNodeId);
        if (currentNodeId == destinationNodeId)
        {
            return true;
        }

        foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
        {
            if (FindFirstPath(graph, branch.ToNodeId, destinationNodeId, visited, path))
            {
                return true;
            }
        }

        path.RemoveAt(path.Count - 1);
        visited.Remove(currentNodeId);
        return false;
    }

    // Several outputs may read one signal (through branches). The first of them in diagram order names the signal;
    // the others get the equation "W = Y", so no two equations define each other in a circle.
    private static Dictionary<string, OutputElement> FindRepresentativeOutputs(Diagram diagram)
    {
        Dictionary<string, OutputElement> outputs = new(StringComparer.Ordinal);
        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
        {
            if (diagram.SignalSource(output.Id, 0) is Element source)
            {
                outputs.TryAdd(source.Id, output);
            }
        }

        return outputs;
    }

    private static Dictionary<string, string> AssignSumNames(
        Diagram diagram,
        ImmutableArray<SumElement> sums,
        Dictionary<string, OutputElement> outputsBySource)
    {
        Dictionary<string, string> names = new(StringComparer.Ordinal);
        HashSet<string> usedNames = diagram.Elements.Select(element => element.Name).ToHashSet(StringComparer.Ordinal);
        int nextIndex = 1;

        foreach (SumElement sum in sums)
        {
            OutputElement? directOutput = outputsBySource.GetValueOrDefault(sum.Id);
            string? label = directOutput is null ? FindSignalLabel(diagram, sum.Id) : null;
            if (directOutput is not null)
            {
                names.Add(sum.Id, directOutput.Name);
                usedNames.Add(directOutput.Name);
                continue;
            }

            // A label that already names another element or signal would merge two different signals.
            if (!string.IsNullOrWhiteSpace(label) && usedNames.Add(label))
            {
                names.Add(sum.Id, label);
                continue;
            }

            string generated;
            do
            {
                generated = $"E{nextIndex++}";
            }
            while (!usedNames.Add(generated));

            names.Add(sum.Id, generated);
        }

        return names;
    }

    private static string? FindSignalLabel(Diagram diagram, string sourceElementId)
    {
        Queue<Wire> pending = new(diagram.OutgoingWires(PortRef.Out(sourceElementId)));
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        while (pending.TryDequeue(out Wire? wire))
        {
            if (!string.IsNullOrWhiteSpace(wire.Label))
            {
                return wire.Label;
            }

            if (FindElement(diagram, wire.To.ElementId) is BranchElement branch && visitedBranches.Add(branch.Id))
            {
                foreach (Wire outgoing in diagram.OutgoingWires(PortRef.Out(branch.Id)))
                {
                    pending.Enqueue(outgoing);
                }
            }
        }

        return null;
    }

    private static SignalTerm TraceInput(
        Diagram diagram,
        string targetElementId,
        int inputIndex,
        IReadOnlyDictionary<string, string> sumNames,
        IReadOnlyDictionary<string, OutputElement> outputsBySource,
        string? tracedOutputId,
        Sign sign)
    {
        ImmutableArray<string>.Builder reverseWireIds = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<Symbol>.Builder reverseBlocks = ImmutableArray.CreateBuilder<Symbol>();
        HashSet<string> visitedBranches = new(StringComparer.Ordinal);
        Wire? wire = diagram.IncomingWire(PortRef.In(targetElementId, inputIndex));

        while (wire is not null)
        {
            reverseWireIds.Add(wire.Id);
            Element source = FindElement(diagram, wire.From.ElementId);
            if (source is BranchElement branch)
            {
                // The signal is named after the output that reads it (E1 = U − H1·Y), except in that output's own equation.
                OutputElement? aliasedOutput = diagram.SignalSource(branch.Id, 0) is Element signal
                    && outputsBySource.TryGetValue(signal.Id, out OutputElement? reader)
                    && reader.Id != tracedOutputId
                    ? reader
                    : null;
                if (aliasedOutput is not null)
                {
                    return CreateTerm(aliasedOutput.Name, aliasedOutput.Id, reverseBlocks, sign, reverseWireIds);
                }

                if (!visitedBranches.Add(branch.Id))
                {
                    throw new DiagramException("Nie można zbudować równań: węzły zaczepowe tworzą zamknięty łańcuch.");
                }

                wire = diagram.IncomingWire(PortRef.In(branch.Id));
                continue;
            }

            if (source is BlockElement block)
            {
                reverseBlocks.Add(new Symbol(block.Name));
                wire = diagram.IncomingWire(PortRef.In(block.Id));
                continue;
            }

            string sourceName = source switch
            {
                InputElement input => input.Name,
                SumElement sum => sumNames[sum.Id],
                _ => throw new DiagramException($"Nie można ustalić źródła sygnału dla elementu „{source.Name}”."),
            };
            return CreateTerm(sourceName, source.Id, reverseBlocks, sign, reverseWireIds);
        }

        throw new DiagramException("Nie można zbudować równania: wejście elementu nie ma źródła sygnału.");
    }

    private static SignalTerm CreateTerm(
        string sourceName,
        string? sourceElementId,
        ImmutableArray<Symbol>.Builder reverseBlocks,
        Sign sign,
        ImmutableArray<string>.Builder reverseWireIds)
    {
        Monomial gain = Monomial.FromFactors(reverseBlocks.Select(block => (block, 1)));
        return new SignalTerm(sourceName, sourceElementId, gain, sign, [.. reverseWireIds.ToImmutable().Reverse()]);
    }

    private static Element FindElement(Diagram diagram, string elementId) => diagram.Elements.FirstOrDefault(element => element.Id == elementId)
        ?? throw new DiagramException($"Nie znaleziono elementu schematu o Id „{elementId}”.");
}
