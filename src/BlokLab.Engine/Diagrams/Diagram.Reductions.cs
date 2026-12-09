using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

public sealed partial record Diagram
{
    /// <summary>
    /// Keeps only the input <paramref name="name"/> (superposition: the other inputs are taken as zero): removes the other
    /// inputs and their wires and the matching inputs of summing junctions, then every element that no longer receives
    /// the signal of the chosen input. Outputs stay, even when they lose their signal.
    /// </summary>
    /// <exception cref="DiagramException">There is no input with that name.</exception>
    public DiagramReduction WithOnlyInput(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (FindByName(name) is not InputElement input)
        {
            throw new DiagramException($"Nie ma wejścia „{name}”. Wybierz jedno z wejść schematu.");
        }

        HashSet<string> powered = [input.Id];
        Queue<string> queue = new([input.Id]);
        while (queue.Count > 0)
        {
            string id = queue.Dequeue();
            foreach (Wire wire in Wires.Where(wire => wire.From.ElementId == id))
            {
                if (powered.Add(wire.To.ElementId))
                {
                    queue.Enqueue(wire.To.ElementId);
                }
            }
        }

        HashSet<string> keep = [.. Elements.Where(element => powered.Contains(element.Id) || element is OutputElement).Select(element => element.Id)];
        return Reduce(keep, expected => expected.InputName == name);
    }

    // The diagram with only the elements in `keep`, summing inputs fed from removed elements taken off (the later inputs
    // move up), and pickoff nodes that are left with one way out merged away.
    private DiagramReduction Reduce(HashSet<string> keep, Func<DiagramExpectation, bool> keepExpectation)
    {
        Dictionary<string, Element> byId = Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        List<SumInputRemoval> removedInputs = [];
        Dictionary<(string Sum, int Old), int> newIndex = [];
        List<Element> elements = [];
        foreach (Element element in Elements.Where(element => keep.Contains(element.Id)))
        {
            if (element is not SumElement sum)
            {
                elements.Add(element);
                continue;
            }

            List<SumInput> inputs = [];
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                Wire? incoming = Wires.FirstOrDefault(wire => wire.To == PortRef.In(sum.Id, index));
                if (incoming is not null && !keep.Contains(incoming.From.ElementId))
                {
                    removedInputs.Add(new SumInputRemoval(sum.Name, index + 1, sum.Inputs[index].Sign, SignalSource(sum.Id, index)?.Name));
                    continue;
                }

                newIndex[(sum.Id, index)] = inputs.Count;
                inputs.Add(sum.Inputs[index]);
            }

            elements.Add(sum with { Inputs = [.. inputs] });
        }

        List<Wire> wires = [];
        foreach (Wire wire in Wires.Where(wire => keep.Contains(wire.From.ElementId) && keep.Contains(wire.To.ElementId)))
        {
            wires.Add(newIndex.TryGetValue((wire.To.ElementId, wire.To.Index), out int moved) ? wire with { To = PortRef.In(wire.To.ElementId, moved) } : wire);
        }

        while (true)
        {
            BranchElement? idle = elements.OfType<BranchElement>().FirstOrDefault(branch =>
                wires.Count(wire => wire.From.ElementId == branch.Id) <= 1);
            if (idle is null)
            {
                break;
            }

            Wire? entering = wires.FirstOrDefault(wire => wire.To.ElementId == idle.Id);
            Wire? leaving = wires.FirstOrDefault(wire => wire.From.ElementId == idle.Id);
            wires.RemoveAll(wire => wire == entering || wire == leaving);
            if (entering is not null && leaving is not null)
            {
                wires.Add(leaving with { From = entering.From, Waypoints = [] });
            }

            elements.Remove(idle);
        }

        Element[] removed = [.. Elements.Where(element => !keep.Contains(element.Id) && element is not BranchElement)];
        string[] unconnected =
        [
            .. elements.OfType<OutputElement>()
                .Where(output => !wires.Any(wire => wire.To.ElementId == output.Id) && Wires.Any(wire => wire.To.ElementId == output.Id))
                .Select(output => output.Name),
        ];
        Diagram reduced = Copy(
            elements: [.. elements],
            wires: [.. wires],
            expectations: [.. Expectations.Where(keepExpectation)]);
        return new DiagramReduction(reduced, [.. removed], [.. removedInputs], [.. unconnected]);
    }
}
