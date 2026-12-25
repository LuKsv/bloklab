// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

// Część rekordu Diagram: odchudzanie schematu do jednego wejścia lub wyjścia.
public sealed partial record Diagram
{
    /// <summary>
    /// Keeps only the input <paramref name="name"/> (superposition: the other inputs are taken as zero): removes the other
    /// inputs and their wires and the matching inputs of summing junctions, then every element that no longer receives
    /// the signal of the chosen input. Outputs stay, even when they lose their signal.
    /// </summary>
    /// <exception cref="DiagramException">There is no input with that name.</exception>
    // Schemat tylko z elementami zasilanymi z danego wejścia.
    public DiagramReduction WithOnlyInput(string name)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // Nie ma takiego wejścia…
        if (FindByName(name) is not InputElement input)
        {
            // …błąd z komunikatem.
            throw new DiagramException($"Nie ma wejścia „{name}”. Wybierz jedno z wejść schematu.");
        }

        // Zasilane (zaczynamy od wejścia).
        HashSet<string> powered = [input.Id];
        // Kolejka (przeszukiwanie wszerz).
        Queue<string> queue = new([input.Id]);
        // Dopóki kolejka niepusta…
        while (queue.Count > 0)
        {
            // …element…
            string id = queue.Dequeue();
            // …dla każdego przewodu z niego…
            foreach (Wire wire in Wires.Where(wire => wire.From.ElementId == id))
            {
                // …nowy cel…
                if (powered.Add(wire.To.ElementId))
                {
                    // …do kolejki.
                    queue.Enqueue(wire.To.ElementId);
                }
            }
        }

        // Zostają zasilane i wyjścia.
        HashSet<string> keep = [.. Elements.Where(element => powered.Contains(element.Id) || element is OutputElement).Select(element => element.Id)];
        // Odchudzamy.
        return Reduce(keep, expected => expected.InputName == name);
    }

    /// <summary>
    /// Keeps only the output <paramref name="name"/>: removes the other outputs and every element that does not
    /// influence it (inputs that do not reach it as well).
    /// </summary>
    /// <exception cref="DiagramException">There is no output with that name.</exception>
    // Schemat tylko z elementami wpływającymi na dane wyjście.
    public DiagramReduction WithOnlyOutput(string name)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // Nie ma takiego wyjścia…
        if (FindByName(name) is not OutputElement output)
        {
            // …błąd z komunikatem.
            throw new DiagramException($"Nie ma wyjścia „{name}”. Wybierz jedno z wyjść schematu.");
        }

        // Wpływające (zaczynamy od wyjścia).
        HashSet<string> influencing = [output.Id];
        // Kolejka (wstecz po przewodach).
        Queue<string> queue = new([output.Id]);
        // Dopóki kolejka niepusta…
        while (queue.Count > 0)
        {
            // …element…
            string id = queue.Dequeue();
            // …dla każdego przewodu do niego…
            foreach (Wire wire in Wires.Where(wire => wire.To.ElementId == id))
            {
                // …nowe źródło…
                if (influencing.Add(wire.From.ElementId))
                {
                    // …do kolejki.
                    queue.Enqueue(wire.From.ElementId);
                }
            }
        }

        // Odchudzamy.
        return Reduce(influencing, expected => expected.OutputName == name);
    }

    /// <summary>
    /// Adds an output named <paramref name="outputName"/> that takes the signal leaving the element
    /// <paramref name="signalElementName"/> (for example the error after a summing junction); when that signal already
    /// goes somewhere, a pickoff node is inserted.
    /// </summary>
    /// <exception cref="DiagramException">The element does not exist or has no output, or the output name is invalid or taken.</exception>
    // Nowe wyjście podłączone do sygnału z danego elementu.
    public Diagram WithOutputAt(string signalElementName, string outputName)
    {
        // Nazwa elementu nie może być null.
        ArgumentNullException.ThrowIfNull(signalElementName);
        // Nazwa wyjścia nie może być null.
        ArgumentNullException.ThrowIfNull(outputName);
        // Element albo błąd.
        Element source = FindByName(signalElementName)
            ?? throw new DiagramException($"Nie ma elementu „{signalElementName}”. Wskaż element, z którego wychodzi sygnał.");
        // Z wyjścia nic nie wychodzi…
        if (source is OutputElement)
        {
            // …błąd.
            throw new DiagramException($"Z wyjścia „{signalElementName}” nie wychodzi żaden sygnał. Wskaż element z wyjściem sygnału.");
        }

        // Poprawna nazwa…
        ValidateName(outputName);
        // …i wolna.
        EnsureNameAvailable(outputName, string.Empty);
        // Wynik.
        Diagram result = this;
        // Sygnał z wyjścia elementu.
        PortRef signal = PortRef.Out(source.Id);
        // Istniejący przewód z wyjścia.
        Wire? existing = source is BranchElement ? null : Wires.FirstOrDefault(wire => wire.From == signal);
        // Prowadzi do rozgałęzienia…
        if (existing is not null && FindElement(existing.To.ElementId) is BranchElement pickoff)
        {
            signal = PortRef.Out(pickoff.Id); // the signal already has a pickoff node: use it
        }
        // Inaczej, gdy jest przewód…
        else if (existing is not null)
        {
            // …id nowego rozgałęzienia…
            string branchId = NextId("e", Elements.Select(element => element.Id));
            // …rozgałęzienie obok elementu…
            BranchElement branch = new(branchId, Naming.NextBranchName(this), new GridPoint(checked(source.Position.X + 1), source.Position.Y));
            // …przewody: stary idzie z rozgałęzienia, nowy do niego…
            ImmutableArray<Wire> wires =
            [
                .. Wires.Select(wire => wire.Id == existing.Id ? wire with { From = PortRef.Out(branchId), Waypoints = [] } : wire),
                new Wire(NextId("w", Wires.Select(wire => wire.Id)), signal, PortRef.In(branchId), [], null),
            ];
            // …schemat…
            result = Copy(elements: Elements.Add(branch), wires: wires);
            // …sygnał z rozgałęzienia.
            signal = PortRef.Out(branchId);
        }

        // Nowe wyjście obok.
        OutputElement added = new(string.Empty, outputName, new GridPoint(checked(source.Position.X + 4), checked(source.Position.Y + 3)));
        // Dodajemy.
        result = result.AddElement(added);
        // Z nadanym id.
        Element created = result.Elements[^1];
        // Łączymy.
        return result.Connect(signal, PortRef.In(created.Id));
    }

    // The diagram with only the elements in `keep`, summing inputs fed from removed elements taken off (the later inputs
    // move up), and pickoff nodes that are left with one way out merged away.
    private DiagramReduction Reduce(HashSet<string> keep, Func<DiagramExpectation, bool> keepExpectation)
    {
        // Elementy po id.
        Dictionary<string, Element> byId = Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        // Usunięte wejścia sumatorów.
        List<SumInputRemoval> removedInputs = [];
        // Nowe numery wejść.
        Dictionary<(string Sum, int Old), int> newIndex = [];
        // Zostające elementy.
        List<Element> elements = [];
        // Dla każdego zostającego…
        foreach (Element element in Elements.Where(element => keep.Contains(element.Id)))
        {
            // …nie sumator…
            if (element is not SumElement sum)
            {
                // …zostaje…
                elements.Add(element);
                // …dalej.
                continue;
            }

            // Wejścia sumatora.
            List<SumInput> inputs = [];
            // Dla każdego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …przewód do niego…
                Wire? incoming = Wires.FirstOrDefault(wire => wire.To == PortRef.In(sum.Id, index));
                // …z usuniętego elementu…
                if (incoming is not null && !keep.Contains(incoming.From.ElementId))
                {
                    // …zapisujemy usunięcie…
                    removedInputs.Add(new SumInputRemoval(sum.Name, index + 1, sum.Inputs[index].Sign, SignalSource(sum.Id, index)?.Name));
                    // …dalej.
                    continue;
                }

                // …nowy numer…
                newIndex[(sum.Id, index)] = inputs.Count;
                // …zostaje.
                inputs.Add(sum.Inputs[index]);
            }

            // Sumator z nowymi wejściami.
            elements.Add(sum with { Inputs = [.. inputs] });
        }

        // Przewody.
        List<Wire> wires = [];
        // Dla każdego przewodu między zostającymi…
        foreach (Wire wire in Wires.Where(wire => keep.Contains(wire.From.ElementId) && keep.Contains(wire.To.ElementId)))
        {
            // …z nowym numerem wejścia.
            wires.Add(newIndex.TryGetValue((wire.To.ElementId, wire.To.Index), out int moved) ? wire with { To = PortRef.In(wire.To.ElementId, moved) } : wire);
        }

        // Powtarzamy…
        while (true)
        {
            // …rozgałęzienie z jednym wyjściem…
            BranchElement? idle = elements.OfType<BranchElement>().FirstOrDefault(branch =>
                wires.Count(wire => wire.From.ElementId == branch.Id) <= 1);
            // …brak…
            if (idle is null)
            {
                // …koniec.
                break;
            }

            // …przewód do niego…
            Wire? entering = wires.FirstOrDefault(wire => wire.To.ElementId == idle.Id);
            // …przewód z niego…
            Wire? leaving = wires.FirstOrDefault(wire => wire.From.ElementId == idle.Id);
            // …usuwamy oba…
            wires.RemoveAll(wire => wire == entering || wire == leaving);
            // …oba były…
            if (entering is not null && leaving is not null)
            {
                // …łączymy bezpośrednio…
                wires.Add(leaving with { From = entering.From, Waypoints = [] });
            }

            // …usuwamy rozgałęzienie.
            elements.Remove(idle);
        }

        // Usunięte (bez rozgałęzień).
        Element[] removed = [.. Elements.Where(element => !keep.Contains(element.Id) && element is not BranchElement)];
        // Wyjścia, które straciły sygnał.
        string[] unconnected =
        [
            .. elements.OfType<OutputElement>()
                .Where(output => !wires.Any(wire => wire.To.ElementId == output.Id) && Wires.Any(wire => wire.To.ElementId == output.Id))
                .Select(output => output.Name),
        ];
        // Nowy schemat.
        Diagram reduced = Copy(
            elements: [.. elements],
            wires: [.. wires],
            expectations: [.. Expectations.Where(keepExpectation)]);
        // Wynik.
        return new DiagramReduction(reduced, [.. removed], [.. removedInputs], [.. unconnected]);
    }
}
