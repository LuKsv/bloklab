using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams;

/// <summary>An immutable block diagram whose elements and wires retain insertion order.</summary>
public sealed partial record Diagram
{
    private Diagram(
        ImmutableArray<Element> elements,
        ImmutableArray<Wire> wires,
        string title,
        ImmutableDictionary<string, string> values,
        ImmutableArray<DiagramExpectation> expectations)
    {
        Elements = elements;
        Wires = wires;
        Title = title;
        Values = values;
        Expectations = expectations;
    }

    /// <summary>An empty diagram.</summary>
    public static Diagram Empty { get; } = new([], [], "", ImmutableDictionary<string, string>.Empty, []);

    /// <summary>Elements in the order they were added.</summary>
    public ImmutableArray<Element> Elements { get; }

    /// <summary>Wires in the order they were connected.</summary>
    public ImmutableArray<Wire> Wires { get; }

    /// <summary>Optional task title.</summary>
    public string Title { get; }

    /// <summary>Parameter values, keyed by symbol name with ordinal, case-sensitive comparison.</summary>
    public ImmutableDictionary<string, string> Values { get; }

    /// <summary>Expected input-to-output transfer expressions for examples and CLI checks.</summary>
    public ImmutableArray<DiagramExpectation> Expectations { get; }

    /// <summary>Returns a copy with the title set to <paramref name="title"/>.</summary>
    public Diagram WithTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return Copy(title: title);
    }

    /// <summary>Returns a copy with a parameter expression added or replaced.</summary>
    /// <exception cref="DiagramException">The parameter name is invalid or reserved.</exception>
    public Diagram WithValue(string name, string expression)
    {
        ValidateName(name);
        ArgumentNullException.ThrowIfNull(expression);
        return Copy(values: Values.SetItem(name, expression));
    }

    /// <summary>Returns a copy with the named parameter removed.</summary>
    public Diagram WithoutValue(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Copy(values: Values.Remove(name));
    }

    /// <summary>Returns a copy with a new ordered list of expected transfers.</summary>
    public Diagram WithExpectations(IEnumerable<DiagramExpectation> expectations)
    {
        ArgumentNullException.ThrowIfNull(expectations);
        ImmutableArray<DiagramExpectation> items = [.. expectations];
        if (items.Any(item => item is null))
        {
            throw new ArgumentException("Lista oczekiwanych wyników nie może zawierać pustych pozycji.", nameof(expectations));
        }

        return Copy(expectations: items);
    }

    /// <summary>Adds an element, assigning the next eN id when its id is empty.</summary>
    /// <exception cref="DiagramException">The id is already in use.</exception>
    public Diagram AddElement(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        string id = string.IsNullOrEmpty(element.Id) ? NextId("e", Elements.Select(item => item.Id)) : element.Id;
        Element added = element with { Id = id };
        if (Elements.Any(existing => existing.Id == id))
        {
            throw new DiagramException($"Id „{id}” jest już zajęte. Dodaj element z innym Id.");
        }

        return Copy(elements: Elements.Add(added));
    }

    internal Diagram AddElementAfter(Element element, string previousElementId)
    {
        int previousIndex = IndexOfElement(previousElementId);
        Diagram addedDiagram = AddElement(element);
        int addedIndex = addedDiagram.Elements.Length - 1;
        Element added = addedDiagram.Elements[addedIndex];
        ImmutableArray<Element> elements = addedDiagram.Elements.RemoveAt(addedIndex).Insert(previousIndex + 1, added);
        return addedDiagram.Copy(elements: elements);
    }

    /// <summary>Removes an element and every wire connected to it.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    public Diagram RemoveElement(string elementId)
    {
        int index = IndexOfElement(elementId);
        ImmutableArray<Element> elements = Elements.RemoveAt(index);
        ImmutableArray<Wire> wires = [.. Wires.Where(wire => wire.From.ElementId != elementId && wire.To.ElementId != elementId)];
        return Copy(elements: elements, wires: wires);
    }

    /// <summary>Connects an existing output port to an existing, unconnected input port.</summary>
    /// <exception cref="DiagramException">A port is missing, directions are wrong, or either port is occupied.</exception>
    public Diagram Connect(PortRef from, PortRef to)
    {
        if (from.Direction != PortDirection.Output || to.Direction != PortDirection.Input)
        {
            throw new DiagramException("Połączenie musi prowadzić z wyjścia elementu do wejścia elementu.");
        }

        Element source = FindElement(from.ElementId);
        Element destination = FindElement(to.ElementId);
        if (!source.Ports().Any(port => port.Reference == from))
        {
            throw new DiagramException($"Element „{source.Name}” nie ma wskazanego portu wyjściowego.");
        }

        if (!destination.Ports().Any(port => port.Reference == to))
        {
            throw new DiagramException($"Element „{destination.Name}” nie ma wskazanego portu wejściowego.");
        }

        if (Wires.Any(wire => wire.To == to))
        {
            throw new DiagramException($"Wejście elementu „{destination.Name}” jest już podłączone.");
        }

        if (source is not BranchElement && Wires.Any(wire => wire.From == from))
        {
            throw new DiagramException($"Z wyjścia elementu „{source.Name}” może wychodzić tylko jeden przewód. Wstaw węzeł zaczepowy P.");
        }

        Wire wire = new(NextId("w", Wires.Select(item => item.Id)), from, to, [], null);
        return Copy(wires: Wires.Add(wire));
    }

    internal Diagram WithWire(Wire wire)
    {
        ArgumentNullException.ThrowIfNull(wire);
        if (Wires.Any(existing => existing.Id == wire.Id) || Wires.Any(existing => existing.To == wire.To))
        {
            throw new DiagramException("Przewód ma powtórzone Id albo jego wejście jest już podłączone.");
        }

        EnsurePort(wire.From, PortDirection.Output);
        EnsurePort(wire.To, PortDirection.Input);
        return Copy(wires: Wires.Add(wire));
    }

    /// <summary>Removes a wire by id.</summary>
    /// <exception cref="DiagramException">No wire has the given id.</exception>
    public Diagram Disconnect(string wireId)
    {
        int index = 0;
        while (index < Wires.Length && Wires[index].Id != wireId)
        {
            index++;
        }

        if (index == Wires.Length)
        {
            throw new DiagramException($"Nie znaleziono przewodu „{wireId}”.");
        }

        return Copy(wires: Wires.RemoveAt(index));
    }

    /// <summary>
    /// Sets the points a wire passes through (manual routing, LAY-011); an empty list gives the wire back to automatic routing.
    /// </summary>
    /// <exception cref="DiagramException">No wire has the given id.</exception>
    public Diagram WithWaypoints(string wireId, IEnumerable<GridPoint> waypoints)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        int index = 0;
        while (index < Wires.Length && Wires[index].Id != wireId)
        {
            index++;
        }

        if (index == Wires.Length)
        {
            throw new DiagramException($"Nie znaleziono przewodu „{wireId}”.");
        }

        return Copy(wires: Wires.SetItem(index, Wires[index] with { Waypoints = [.. waypoints] }));
    }

    /// <summary>Moves an element to a new grid position.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    public Diagram MoveElement(string elementId, GridPoint position)
    {
        int index = IndexOfElement(elementId);
        return Copy(elements: Elements.SetItem(index, Elements[index] with { Position = position }));
    }

    /// <summary>Replaces an element while preserving its id and insertion position.</summary>
    /// <exception cref="DiagramException">The id is absent, its name is invalid or duplicated, or a connected port would disappear.</exception>
    public Diagram ReplaceElement(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        int index = IndexOfElement(element.Id);
        ValidateName(element.Name);
        EnsureNameAvailable(element.Name, element.Id);
        ImmutableArray<Element> elements = Elements.SetItem(index, element);
        EnsureWiresFit(elements, Wires);
        return Copy(elements: elements);
    }

    /// <summary>Changes an element name without changing its id or insertion position.</summary>
    /// <exception cref="DiagramException">The id is absent, or the name is invalid, reserved or already in use.</exception>
    public Diagram Rename(string elementId, string name)
    {
        int index = IndexOfElement(elementId);
        ValidateName(name);
        EnsureNameAvailable(name, elementId);
        return Copy(elements: Elements.SetItem(index, Elements[index] with { Name = name }));
    }

    /// <summary>
    /// A text that is the same for diagrams differing only in ids, names, positions, wire routes or the order of
    /// elements and wires, and different when a connection, a sign, an element kind or a block's transfer function
    /// differs. Used to recognise a state already seen while searching for transformations.
    /// </summary>
    public string StructuralKey() => Diagrams.StructuralKey.Of(this);

    /// <summary>Returns the wire entering a port, or null when the input is not connected.</summary>
    /// <exception cref="DiagramException">The element or input port does not exist.</exception>
    public Wire? IncomingWire(PortRef input)
    {
        EnsurePort(input, PortDirection.Input);
        return Wires.FirstOrDefault(wire => wire.To == input);
    }

    /// <summary>Returns wires leaving a port in connection order.</summary>
    /// <exception cref="DiagramException">The element or output port does not exist.</exception>
    public ImmutableArray<Wire> OutgoingWires(PortRef output)
    {
        EnsurePort(output, PortDirection.Output);
        return [.. Wires.Where(wire => wire.From == output)];
    }

    /// <summary>
    /// Finds the element that generated the signal entering an input, walking backwards through any pickoff nodes.
    /// Returns null if the input, or the upstream side of a pickoff, is not connected.
    /// </summary>
    /// <exception cref="DiagramException">The element or input port does not exist, or pickoff nodes form a cycle.</exception>
    public Element? SignalSource(string elementId, int inputIndex)
    {
        PortRef input = PortRef.In(elementId, inputIndex);
        Wire? wire = IncomingWire(input);
        HashSet<string> visitedBranches = [];
        while (wire is not null)
        {
            Element source = FindElement(wire.From.ElementId);
            if (source is not BranchElement)
            {
                return source;
            }

            if (!visitedBranches.Add(source.Id))
            {
                throw new DiagramException("Nie można ustalić źródła sygnału: węzły zaczepowe tworzą zamknięty łańcuch.");
            }

            wire = IncomingWire(PortRef.In(source.Id));
        }

        return null;
    }

    /// <summary>Returns distinct elements reached directly by this element's wires, in wire order.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    public ImmutableArray<Element> Successors(string elementId) => Neighbours(elementId, successors: true);

    /// <summary>Returns distinct elements connected directly into this element, in wire order.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    public ImmutableArray<Element> Predecessors(string elementId) => Neighbours(elementId, successors: false);

    /// <summary>Finds an element by its exact, case-sensitive name, or returns null.</summary>
    public Element? FindByName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Elements.FirstOrDefault(element => element.Name == name);
    }

    /// <summary>Inserts pickoff nodes for shared outputs and merges directly connected pickoff nodes.</summary>
    public Diagram NormalizeBranches()
    {
        Diagram result = this;
        foreach (Element source in result.Elements.Where(element => element is not BranchElement).ToArray())
        {
            ImmutableArray<Wire> outgoing = result.Wires.Where(wire => wire.From == PortRef.Out(source.Id)).ToImmutableArray();
            if (outgoing.Length < 2)
            {
                continue;
            }

            string branchId = NextId("e", result.Elements.Select(element => element.Id));
            string branchName = Naming.NextBranchName(result);
            BranchElement branch = new(branchId, branchName, new GridPoint(checked(source.Position.X + 1), source.Position.Y));
            ImmutableArray<Wire>.Builder wires = ImmutableArray.CreateBuilder<Wire>(result.Wires.Length + 1);
            foreach (Wire wire in result.Wires)
            {
                wires.Add(wire.From == PortRef.Out(source.Id) ? wire with { From = PortRef.Out(branchId) } : wire);
            }

            wires.Add(new Wire(NextId("w", result.Wires.Select(wire => wire.Id)), PortRef.Out(source.Id), PortRef.In(branchId), [], null));
            result = result.Copy(elements: result.Elements.Add(branch), wires: wires.ToImmutable());
        }

        while (true)
        {
            Wire? link = result.Wires.FirstOrDefault(wire =>
                result.Elements.FirstOrDefault(element => element.Id == wire.From.ElementId) is BranchElement
                && result.Elements.FirstOrDefault(element => element.Id == wire.To.ElementId) is BranchElement);
            if (link is null)
            {
                return result;
            }

            string parentId = link.From.ElementId;
            string childId = link.To.ElementId;
            ImmutableArray<Wire> wires = [.. result.Wires
                .Where(wire => wire.Id != link.Id)
                .Select(wire => wire.From.ElementId == childId ? wire with { From = PortRef.Out(parentId) } : wire)];
            ImmutableArray<Element> elements = [.. result.Elements.Where(element => element.Id != childId)];
            result = result.Copy(elements: elements, wires: wires);
        }
    }

    private Diagram Copy(
        ImmutableArray<Element>? elements = null,
        ImmutableArray<Wire>? wires = null,
        string? title = null,
        ImmutableDictionary<string, string>? values = null,
        ImmutableArray<DiagramExpectation>? expectations = null) =>
        new(elements ?? Elements, wires ?? Wires, title ?? Title, values ?? Values, expectations ?? Expectations);

    private int IndexOfElement(string elementId)
    {
        int index = 0;
        while (index < Elements.Length && Elements[index].Id != elementId)
        {
            index++;
        }

        return index < Elements.Length ? index : throw new DiagramException($"Nie znaleziono elementu o Id „{elementId}”.");
    }

    private Element FindElement(string elementId) => Elements.FirstOrDefault(element => element.Id == elementId)
        ?? throw new DiagramException($"Nie znaleziono elementu o Id „{elementId}”.");

    private void EnsurePort(PortRef port, PortDirection direction)
    {
        if (port.Direction != direction)
        {
            string message = direction == PortDirection.Input
                ? "Wskazano port wyjściowy zamiast wejściowego."
                : "Wskazano port wejściowy zamiast wyjściowego.";
            throw new DiagramException(message);
        }

        Element element = FindElement(port.ElementId);
        if (!element.Ports().Any(candidate => candidate.Reference == port))
        {
            string expected = direction == PortDirection.Input ? "wejściowego" : "wyjściowego";
            throw new DiagramException($"Element „{element.Name}” nie ma wskazanego portu {expected}.");
        }
    }

    private ImmutableArray<Element> Neighbours(string elementId, bool successors)
    {
        _ = FindElement(elementId);
        HashSet<string> seen = [];
        ImmutableArray<Element>.Builder result = ImmutableArray.CreateBuilder<Element>();
        foreach (Wire wire in Wires)
        {
            string candidateId = successors ? wire.To.ElementId : wire.From.ElementId;
            string currentId = successors ? wire.From.ElementId : wire.To.ElementId;
            if (currentId == elementId && seen.Add(candidateId))
            {
                result.Add(FindElement(candidateId));
            }
        }

        return result.ToImmutable();
    }

    private void EnsureNameAvailable(string name, string? exceptId = null)
    {
        if (Elements.Any(element => element.Id != exceptId && element.Name == name))
        {
            throw new DiagramException($"Nazwa „{name}” jest już używana. Wpisz inną nazwę.");
        }
    }

    private static void ValidateName(string name)
    {
        if (!Symbol.TryCreate(name, out _, out string? error))
        {
            throw new DiagramException(error!);
        }

        if (name == "s")
        {
            throw new DiagramException("Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę elementu.");
        }
    }

    private static string NextId(string prefix, IEnumerable<string> ids)
    {
        int max = 0;
        foreach (string id in ids)
        {
            if (id.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(id.AsSpan(prefix.Length), out int number))
            {
                max = Math.Max(max, number);
            }
        }

        return $"{prefix}{checked(max + 1)}";
    }

    private static void EnsureWiresFit(ImmutableArray<Element> elements, ImmutableArray<Wire> wires)
    {
        foreach (Wire wire in wires)
        {
            Element? source = elements.FirstOrDefault(element => element.Id == wire.From.ElementId);
            Element? destination = elements.FirstOrDefault(element => element.Id == wire.To.ElementId);
            if (source is null || destination is null
                || !source.Ports().Any(port => port.Reference == wire.From)
                || !destination.Ports().Any(port => port.Reference == wire.To))
            {
                throw new DiagramException("Nie można zastąpić elementu: podłączony przewód odwołuje się do portu, którego już nie ma.");
            }

            if (wires.Count(candidate => candidate.To == wire.To) > 1)
            {
                throw new DiagramException("Nie można zastąpić elementu: jego wejście miałoby więcej niż jeden przewód.");
            }

            if (source is not BranchElement && wires.Count(candidate => candidate.From == wire.From) > 1)
            {
                throw new DiagramException("Nie można zastąpić elementu: z jego wyjścia wychodzi więcej niż jeden przewód.");
            }
        }
    }
}
