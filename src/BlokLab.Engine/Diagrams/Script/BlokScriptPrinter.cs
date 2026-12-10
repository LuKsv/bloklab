using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Writes diagrams as deterministic canonical BlokScript.</summary>
public static class BlokScriptPrinter
{
    /// <summary>Prints declarations, main paths, remaining connection chains, values and expected transfers deterministically.</summary>
    public static string Print(Diagram diagram) => Print(diagram, includePositions: true);

    /// <summary>Prints the diagram; without positions the <c>@Name x,y</c> lines are left out (for a readable text view).</summary>
    /// <param name="diagram">Diagram to print.</param>
    /// <param name="includePositions">Whether to append element positions and orientations.</param>
    public static string Print(Diagram diagram, bool includePositions)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        List<string> lines = [];
        if (!string.IsNullOrWhiteSpace(diagram.Title))
        {
            lines.Add($"tytuł: {diagram.Title.Trim()}");
        }

        AddDeclaration("wejścia", diagram.Elements.OfType<InputElement>().Select(element => element.Name));
        AddDeclaration("wyjścia", diagram.Elements.OfType<OutputElement>().Select(element => element.Name));
        AddDeclaration("sumatory", diagram.Elements.OfType<SumElement>().Select(element => element.Name));
        AddDeclaration("węzły", diagram.Elements.OfType<BranchElement>().Select(element => element.Name));
        AddDeclaration("bloki", diagram.Elements.OfType<BlockElement>().Select(element => element.Name));

        Dictionary<string, Element> elementsById = diagram.Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        HashSet<string> printedWireIds = new(StringComparer.Ordinal);
        List<List<Wire>> chains = [];
        foreach (OutputElement output in diagram.Elements.OfType<OutputElement>().OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            ImmutableArray<Wire> path = FindMainPath(diagram, elementsById, output);
            List<Wire> chain = [];
            foreach (Wire wire in path)
            {
                if (!printedWireIds.Add(wire.Id))
                {
                    AddPending(chain);
                    chain = [];
                    continue;
                }

                chain.Add(wire);
            }

            AddPending(chain);
        }

        List<Wire> remaining = [.. diagram.Wires.Where(wire => !printedWireIds.Contains(wire.Id))];
        while (remaining.Count > 0)
        {
            Wire start = FindRemainingStart(remaining, elementsById);
            List<Wire> chain = [];
            Wire current = start;
            while (true)
            {
                chain.Add(current);
                remaining.Remove(current);
                Element target = elementsById[current.To.ElementId];
                Wire[] next = [.. remaining.Where(wire => wire.From.ElementId == target.Id)];
                if (next.Length != 1)
                {
                    break;
                }

                current = next[0];
            }

            AddPending(chain);
        }

        foreach (List<Wire> chain in OrderBySumInputIndex(chains, elementsById))
        {
            AddChain(chain);
        }

        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null).OrderBy(block => block.Name, StringComparer.Ordinal))
        {
            lines.Add($"{block.Name} = {block.Value}");
        }

        foreach ((string name, string expression) in diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            lines.Add($"{name} = {expression}");
        }

        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            lines.Add($"oczekiwane {expectation.OutputName}/{expectation.InputName} = {expectation.Expression}");
        }

        bool hasLayout = includePositions && diagram.Elements.Any(element => element.Position != default || OrientationOf(element) != Orientation.Right || element is BlockElement { Size: not BlockSize.Normal });
        if (hasLayout)
        {
            foreach (Element element in diagram.Elements.OrderBy(item => item.Name, StringComparer.Ordinal))
            {
                string orientation = OrientationOf(element) switch
                {
                    Orientation.Right => "",
                    Orientation.Left => " odwrócony",
                    Orientation.Up => " góra",
                    Orientation.Down => " dół",
                    _ => throw new ArgumentOutOfRangeException(nameof(diagram), "Orientacja elementu jest nieobsługiwana."),
                };
                string size = element is BlockElement { Size: not BlockSize.Normal } sized ? (sized.Size == BlockSize.Small ? " mały" : " duży") : "";
                lines.Add($"@{element.Name} {element.Position.X},{element.Position.Y}{orientation}{size}");
            }
        }

        return string.Join('\n', lines);

        void AddPending(List<Wire> chain)
        {
            if (chain.Count > 0)
            {
                chains.Add(chain);
            }
        }

        void AddChain(List<Wire> chain)
        {
            if (chain.Count == 0)
            {
                return;
            }

            List<string> parts = [elementsById[chain[0].From.ElementId].Name];
            foreach (Wire wire in chain)
            {
                Element target = elementsById[wire.To.ElementId];
                string sign = target is SumElement sum
                    ? sum.Inputs[wire.To.Index].Sign == Sign.Minus ? "-" : "+"
                    : "";
                parts.Add(sign + target.Name);
            }

            lines.Add(string.Join(" -> ", parts));
        }

        void AddDeclaration(string keyword, IEnumerable<string> names)
        {
            string[] declared = [.. names.Order(StringComparer.Ordinal)];
            if (declared.Length > 0)
            {
                lines.Add($"{keyword}: {string.Join(", ", declared)}");
            }
        }
    }

    private static ImmutableArray<Wire> FindMainPath(
        Diagram diagram,
        Dictionary<string, Element> elementsById,
        OutputElement output)
    {
        foreach (InputElement input in diagram.Elements.OfType<InputElement>().OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            PriorityQueue<string, (int Distance, int SumPortOrder, int Sequence)> pending = new();
            Dictionary<string, (int Distance, int SumPortOrder)> bestPriority = new(StringComparer.Ordinal)
            {
                [input.Id] = (0, 0),
            };
            Dictionary<string, (string PreviousId, Wire Wire)> previous = new(StringComparer.Ordinal);
            int sequence = 0;
            pending.Enqueue(input.Id, (0, 0, sequence++));

            while (pending.TryDequeue(out string? currentId, out (int Distance, int SumPortOrder, int Sequence) priority))
            {
                if (bestPriority[currentId] != (priority.Distance, priority.SumPortOrder))
                {
                    continue;
                }

                if (currentId == output.Id)
                {
                    List<Wire> path = [];
                    string targetId = output.Id;
                    while (targetId != input.Id)
                    {
                        (string previousId, Wire wire) = previous[targetId];
                        path.Add(wire);
                        targetId = previousId;
                    }

                    path.Reverse();
                    return [.. path];
                }

                if (elementsById[currentId] is OutputElement)
                {
                    continue;
                }

                foreach (Wire wire in diagram.OutgoingWires(PortRef.Out(currentId))
                    .OrderBy(candidate => elementsById[candidate.To.ElementId].Name, StringComparer.Ordinal)
                    .ThenBy(candidate => candidate.To.Index))
                {
                    Element target = elementsById[wire.To.ElementId];
                    int distance = priority.Distance + 1;
                    int sumPortOrder = priority.SumPortOrder + (target is SumElement ? wire.To.Index : 0);
                    if (!bestPriority.TryGetValue(target.Id, out (int Distance, int SumPortOrder) best)
                        || (distance, sumPortOrder).CompareTo(best) < 0)
                    {
                        bestPriority[target.Id] = (distance, sumPortOrder);
                        previous[target.Id] = (currentId, wire);
                        pending.Enqueue(target.Id, (distance, sumPortOrder, sequence++));
                    }
                }
            }
        }

        return [];
    }

    /// <summary>
    /// Reorders chains, splitting them when needed, so that wires into each summing junction are printed in input-index order.
    /// The parser numbers sum inputs by order of appearance, so this keeps <c>Parse(Print(d))</c> structurally equal to <c>d</c>.
    /// Chains that already respect the order are returned unchanged.
    /// </summary>
    private static List<List<Wire>> OrderBySumInputIndex(List<List<Wire>> chains, Dictionary<string, Element> elementsById)
    {
        List<List<Wire>> pending = [.. chains.Select(chain => new List<Wire>(chain))];
        Dictionary<string, int> nextSumInput = new(StringComparer.Ordinal);
        List<List<Wire>> ordered = [];
        while (pending.Count > 0)
        {
            int chainIndex = pending.FindIndex(chain => IsReady(chain[0]));
            if (chainIndex < 0)
            {
                // Every chain starts with a wire that must wait; split off the first ready wire found inside a chain.
                chainIndex = pending.FindIndex(chain => chain.Exists(IsReady));
                if (chainIndex < 0)
                {
                    // A sum input without a wire (an unfinished diagram) leaves a gap; skip past it.
                    Wire head = pending[0][0];
                    nextSumInput[head.To.ElementId] = head.To.Index;
                    continue;
                }

                List<Wire> blocked = pending[chainIndex];
                int splitAt = blocked.FindIndex(IsReady);
                pending.Insert(chainIndex + 1, blocked[splitAt..]);
                pending[chainIndex] = blocked[..splitAt];
                chainIndex++;
            }

            List<Wire> source = pending[chainIndex];
            List<Wire> emitted = [];
            while (source.Count > 0 && IsReady(source[0]))
            {
                Wire wire = source[0];
                source.RemoveAt(0);
                emitted.Add(wire);
                if (elementsById[wire.To.ElementId] is SumElement)
                {
                    nextSumInput[wire.To.ElementId] = wire.To.Index + 1;
                }
            }

            ordered.Add(emitted);
            if (source.Count == 0)
            {
                pending.RemoveAt(chainIndex);
            }
        }

        return ordered;

        bool IsReady(Wire wire) =>
            elementsById[wire.To.ElementId] is not SumElement
            || wire.To.Index == nextSumInput.GetValueOrDefault(wire.To.ElementId);
    }

    private static Wire FindRemainingStart(List<Wire> remaining, Dictionary<string, Element> elementsById)
    {
        HashSet<string> sourcesWithIncoming = remaining.Select(wire => wire.To.ElementId).ToHashSet(StringComparer.Ordinal);
        return remaining
            .OrderBy(wire => sourcesWithIncoming.Contains(wire.From.ElementId) ? 1 : 0)
            .ThenBy(wire => SourcePriority(elementsById[wire.From.ElementId]))
            .ThenBy(wire => elementsById[wire.From.ElementId].Name, StringComparer.Ordinal)
            .ThenBy(wire => elementsById[wire.To.ElementId].Name, StringComparer.Ordinal)
            .ThenBy(wire => wire.From.Index)
            .ThenBy(wire => wire.To.Index)
            .First();
    }

    private static int SourcePriority(Element source) => source switch
    {
        InputElement => 0,
        BranchElement => 1,
        BlockElement => 2,
        SumElement => 3,
        _ => 4,
    };

    private static Orientation OrientationOf(Element element) => element switch
    {
        BlockElement block => block.Orientation,
        SumElement sum => sum.Orientation,
        _ => Orientation.Right,
    };
}
