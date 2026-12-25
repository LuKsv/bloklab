// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>An immutable block diagram whose elements and wires retain insertion order.</summary>
// Schemat blokowy: elementy, przewody, tytuł, wartości, oczekiwania; rekord niezmienny (każda zmiana zwraca nowy schemat).
public sealed partial record Diagram
{
    // Prywatny konstruktor: nowe schematy tylko przez metody With…/Add….
    private Diagram(
        ImmutableArray<Element> elements,
        ImmutableArray<Wire> wires,
        string title,
        ImmutableDictionary<string, string> values,
        ImmutableArray<DiagramExpectation> expectations)
    {
        // Elementy.
        Elements = elements;
        // Przewody.
        Wires = wires;
        // Tytuł.
        Title = title;
        // Wartości parametrów.
        Values = values;
        // Oczekiwane wyniki.
        Expectations = expectations;
    }

    /// <summary>An empty diagram.</summary>
    // Pusty schemat.
    public static Diagram Empty { get; } = new([], [], "", ImmutableDictionary<string, string>.Empty, []);

    /// <summary>Elements in the order they were added.</summary>
    // Elementy.
    public ImmutableArray<Element> Elements { get; }

    /// <summary>Wires in the order they were connected.</summary>
    // Przewody.
    public ImmutableArray<Wire> Wires { get; }

    /// <summary>Optional task title.</summary>
    // Tytuł.
    public string Title { get; }

    /// <summary>Parameter values, keyed by symbol name with ordinal, case-sensitive comparison.</summary>
    // Wartości parametrów (nazwa → wzór).
    public ImmutableDictionary<string, string> Values { get; }

    /// <summary>Expected input-to-output transfer expressions for examples and CLI checks.</summary>
    // Oczekiwane wyniki.
    public ImmutableArray<DiagramExpectation> Expectations { get; }

    /// <summary>Returns a copy with the title set to <paramref name="title"/>.</summary>
    // Nowy schemat z tytułem.
    public Diagram WithTitle(string title)
    {
        // Tytuł nie może być null.
        ArgumentNullException.ThrowIfNull(title);
        // Kopia z nowym tytułem.
        return Copy(title: title);
    }

    /// <summary>Returns a copy with a parameter expression added or replaced.</summary>
    /// <exception cref="DiagramException">The parameter name is invalid or reserved.</exception>
    // Nowy schemat z wartością parametru.
    public Diagram WithValue(string name, string expression)
    {
        // Poprawna nazwa.
        ValidateName(name);
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(expression);
        // Kopia z wartością.
        return Copy(values: Values.SetItem(name, expression));
    }

    /// <summary>Returns a copy with the named parameter removed.</summary>
    // Nowy schemat bez wartości parametru.
    public Diagram WithoutValue(string name)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // Kopia bez wartości.
        return Copy(values: Values.Remove(name));
    }

    /// <summary>Returns a copy with a new ordered list of expected transfers.</summary>
    // Nowy schemat z oczekiwanymi wynikami.
    public Diagram WithExpectations(IEnumerable<DiagramExpectation> expectations)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(expectations);
        // Kopiujemy.
        ImmutableArray<DiagramExpectation> items = [.. expectations];
        // Pusta pozycja…
        if (items.Any(item => item is null))
        {
            // …błąd.
            throw new ArgumentException("Lista oczekiwanych wyników nie może zawierać pustych pozycji.", nameof(expectations));
        }

        // Kopia.
        return Copy(expectations: items);
    }

    /// <summary>Adds an element, assigning the next eN id when its id is empty.</summary>
    /// <exception cref="DiagramException">The id is already in use.</exception>
    // Nowy schemat z dodanym elementem (puste id: nadajemy następne).
    public Diagram AddElement(Element element)
    {
        // Element nie może być null.
        ArgumentNullException.ThrowIfNull(element);
        // Id: podane albo następne wolne.
        string id = string.IsNullOrEmpty(element.Id) ? NextId("e", Elements.Select(item => item.Id)) : element.Id;
        // Element z id.
        Element added = element with { Id = id };
        // Id zajęte…
        if (Elements.Any(existing => existing.Id == id))
        {
            // …błąd.
            throw new DiagramException($"Id „{id}” jest już zajęte. Dodaj element z innym Id.");
        }

        // Kopia z elementem.
        return Copy(elements: Elements.Add(added));
    }

    // Dodaje element zaraz za innym (kolejność na liście).
    internal Diagram AddElementAfter(Element element, string previousElementId)
    {
        // Miejsce poprzedniego.
        int previousIndex = IndexOfElement(previousElementId);
        // Dodajemy na końcu.
        Diagram addedDiagram = AddElement(element);
        // Miejsce dodanego.
        int addedIndex = addedDiagram.Elements.Length - 1;
        // Dodany.
        Element added = addedDiagram.Elements[addedIndex];
        // Przenosimy za poprzedni.
        ImmutableArray<Element> elements = addedDiagram.Elements.RemoveAt(addedIndex).Insert(previousIndex + 1, added);
        // Kopia.
        return addedDiagram.Copy(elements: elements);
    }

    /// <summary>Removes an element and every wire connected to it.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    // Nowy schemat bez elementu i jego przewodów.
    public Diagram RemoveElement(string elementId)
    {
        // Miejsce elementu.
        int index = IndexOfElement(elementId);
        // Bez elementu.
        ImmutableArray<Element> elements = Elements.RemoveAt(index);
        // Bez jego przewodów.
        ImmutableArray<Wire> wires = [.. Wires.Where(wire => wire.From.ElementId != elementId && wire.To.ElementId != elementId)];
        // Kopia.
        return Copy(elements: elements, wires: wires);
    }

    /// <summary>Connects an existing output port to an existing, unconnected input port.</summary>
    /// <exception cref="DiagramException">A port is missing, directions are wrong, or either port is occupied.</exception>
    // Nowy schemat z przewodem z wyjścia do wejścia.
    public Diagram Connect(PortRef from, PortRef to)
    {
        // Złe kierunki…
        if (from.Direction != PortDirection.Output || to.Direction != PortDirection.Input)
        {
            // …błąd.
            throw new DiagramException("Połączenie musi prowadzić z wyjścia elementu do wejścia elementu.");
        }

        // Źródło.
        Element source = FindElement(from.ElementId);
        // Cel.
        Element destination = FindElement(to.ElementId);
        // Źródło nie ma portu…
        if (!source.Ports().Any(port => port.Reference == from))
        {
            // …błąd.
            throw new DiagramException($"Element „{source.Name}” nie ma wskazanego portu wyjściowego.");
        }

        // Cel nie ma portu…
        if (!destination.Ports().Any(port => port.Reference == to))
        {
            // …błąd.
            throw new DiagramException($"Element „{destination.Name}” nie ma wskazanego portu wejściowego.");
        }

        // Wejście zajęte…
        if (Wires.Any(wire => wire.To == to))
        {
            // …błąd.
            throw new DiagramException($"Wejście elementu „{destination.Name}” jest już podłączone.");
        }

        // Drugi przewód z wyjścia (poza rozgałęzieniem)…
        if (source is not BranchElement && Wires.Any(wire => wire.From == from))
        {
            // …błąd.
            throw new DiagramException($"Z wyjścia elementu „{source.Name}” może wychodzić tylko jeden przewód. Wstaw węzeł zaczepowy P.");
        }

        // Nowy przewód.
        Wire wire = new(NextId("w", Wires.Select(item => item.Id)), from, to, [], null);
        // Kopia z przewodem.
        return Copy(wires: Wires.Add(wire));
    }

    // Dodaje gotowy przewód (przy wczytywaniu pliku).
    internal Diagram WithWire(Wire wire)
    {
        // Przewód nie może być null.
        ArgumentNullException.ThrowIfNull(wire);
        // Powtórzone id albo zajęte wejście…
        if (Wires.Any(existing => existing.Id == wire.Id) || Wires.Any(existing => existing.To == wire.To))
        {
            // …błąd.
            throw new DiagramException("Przewód ma powtórzone Id albo jego wejście jest już podłączone.");
        }

        // Port źródła istnieje.
        EnsurePort(wire.From, PortDirection.Output);
        // Port celu istnieje.
        EnsurePort(wire.To, PortDirection.Input);
        // Kopia z przewodem.
        return Copy(wires: Wires.Add(wire));
    }

    /// <summary>Removes a wire by id.</summary>
    /// <exception cref="DiagramException">No wire has the given id.</exception>
    // Nowy schemat bez przewodu.
    public Diagram Disconnect(string wireId)
    {
        // Szukamy przewodu…
        int index = 0;
        // …dopóki nie znaleziony…
        while (index < Wires.Length && Wires[index].Id != wireId)
        {
            // …dalej.
            index++;
        }

        // Nie ma…
        if (index == Wires.Length)
        {
            // …błąd.
            throw new DiagramException($"Nie znaleziono przewodu „{wireId}”.");
        }

        // Kopia bez przewodu.
        return Copy(wires: Wires.RemoveAt(index));
    }

    /// <summary>
    /// Sets the points a wire passes through (manual routing, LAY-011); an empty list gives the wire back to automatic routing.
    /// </summary>
    /// <exception cref="DiagramException">No wire has the given id.</exception>
    // Nowy schemat z punktami załamania przewodu.
    public Diagram WithWaypoints(string wireId, IEnumerable<GridPoint> waypoints)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(waypoints);
        // Szukamy przewodu…
        int index = 0;
        // …dopóki nie znaleziony…
        while (index < Wires.Length && Wires[index].Id != wireId)
        {
            // …dalej.
            index++;
        }

        // Nie ma…
        if (index == Wires.Length)
        {
            // …błąd.
            throw new DiagramException($"Nie znaleziono przewodu „{wireId}”.");
        }

        // Kopia z punktami.
        return Copy(wires: Wires.SetItem(index, Wires[index] with { Waypoints = [.. waypoints] }));
    }

    /// <summary>Moves an element to a new grid position.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    // Nowy schemat z przesuniętym elementem.
    public Diagram MoveElement(string elementId, GridPoint position)
    {
        // Miejsce elementu.
        int index = IndexOfElement(elementId);
        // Kopia z nowym położeniem.
        return Copy(elements: Elements.SetItem(index, Elements[index] with { Position = position }));
    }

    /// <summary>Replaces an element while preserving its id and insertion position.</summary>
    /// <exception cref="DiagramException">The id is absent, its name is invalid or duplicated, or a connected port would disappear.</exception>
    // Nowy schemat z podmienionym elementem (to samo id).
    public Diagram ReplaceElement(Element element)
    {
        // Element nie może być null.
        ArgumentNullException.ThrowIfNull(element);
        // Miejsce.
        int index = IndexOfElement(element.Id);
        // Poprawna nazwa…
        ValidateName(element.Name);
        // …i wolna.
        EnsureNameAvailable(element.Name, element.Id);
        // Podmieniamy.
        ImmutableArray<Element> elements = Elements.SetItem(index, element);
        // Przewody pasują do portów.
        EnsureWiresFit(elements, Wires);
        // Kopia.
        return Copy(elements: elements);
    }

    /// <summary>Changes an element name without changing its id or insertion position.</summary>
    /// <exception cref="DiagramException">The id is absent, or the name is invalid, reserved or already in use.</exception>
    // Nowy schemat ze zmienioną nazwą elementu.
    public Diagram Rename(string elementId, string name)
    {
        // Miejsce.
        int index = IndexOfElement(elementId);
        // Poprawna nazwa…
        ValidateName(name);
        // …i wolna.
        EnsureNameAvailable(name, elementId);
        // Kopia z nową nazwą.
        return Copy(elements: Elements.SetItem(index, Elements[index] with { Name = name }));
    }

    /// <summary>
    /// A text that is the same for diagrams differing only in ids, names, positions, wire routes or the order of
    /// elements and wires, and different when a connection, a sign, an element kind or a block's transfer function
    /// differs. Used to recognise a state already seen while searching for transformations.
    /// </summary>
    // Klucz struktury schematu.
    public string StructuralKey() => Diagrams.StructuralKey.Of(this);

    /// <summary>Returns the wire entering a port, or null when the input is not connected.</summary>
    /// <exception cref="DiagramException">The element or input port does not exist.</exception>
    // Przewód do danego wejścia (null, gdy brak).
    public Wire? IncomingWire(PortRef input)
    {
        // Port istnieje.
        EnsurePort(input, PortDirection.Input);
        // Przewód.
        return Wires.FirstOrDefault(wire => wire.To == input);
    }

    /// <summary>Returns wires leaving a port in connection order.</summary>
    /// <exception cref="DiagramException">The element or output port does not exist.</exception>
    // Przewody z danego wyjścia.
    public ImmutableArray<Wire> OutgoingWires(PortRef output)
    {
        // Port istnieje.
        EnsurePort(output, PortDirection.Output);
        // Przewody.
        return [.. Wires.Where(wire => wire.From == output)];
    }

    /// <summary>
    /// Finds the element that generated the signal entering an input, walking backwards through any pickoff nodes.
    /// Returns null if the input, or the upstream side of a pickoff, is not connected.
    /// </summary>
    /// <exception cref="DiagramException">The element or input port does not exist, or pickoff nodes form a cycle.</exception>
    // Element, z którego płynie sygnał do wejścia (przez rozgałęzienia).
    public Element? SignalSource(string elementId, int inputIndex)
    {
        // Port wejścia.
        PortRef input = PortRef.In(elementId, inputIndex);
        // Przewód do niego.
        Wire? wire = IncomingWire(input);
        // Odwiedzone rozgałęzienia.
        HashSet<string> visitedBranches = [];
        // Dopóki jest przewód…
        while (wire is not null)
        {
            // …źródło…
            Element source = FindElement(wire.From.ElementId);
            // …nie rozgałęzienie…
            if (source is not BranchElement)
            {
                // …zwracamy…
                return source;
            }

            // …rozgałęzienie drugi raz: cykl…
            if (!visitedBranches.Add(source.Id))
            {
                // …błąd…
                throw new DiagramException("Nie można ustalić źródła sygnału: węzły zaczepowe tworzą zamknięty łańcuch.");
            }

            // …przewód do rozgałęzienia.
            wire = IncomingWire(PortRef.In(source.Id));
        }

        // Nic nie podłączono.
        return null;
    }

    /// <summary>Returns distinct elements reached directly by this element's wires, in wire order.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    // Następniki elementu.
    public ImmutableArray<Element> Successors(string elementId) => Neighbours(elementId, successors: true);

    /// <summary>Returns distinct elements connected directly into this element, in wire order.</summary>
    /// <exception cref="DiagramException">No element has the given id.</exception>
    // Poprzedniki elementu.
    public ImmutableArray<Element> Predecessors(string elementId) => Neighbours(elementId, successors: false);

    /// <summary>Finds an element by its exact, case-sensitive name, or returns null.</summary>
    // Element o danej nazwie (null, gdy brak).
    public Element? FindByName(string name)
    {
        // Nazwa nie może być null.
        ArgumentNullException.ThrowIfNull(name);
        // Pierwszy z nazwą.
        return Elements.FirstOrDefault(element => element.Name == name);
    }

    /// <summary>Inserts pickoff nodes for shared outputs and merges directly connected pickoff nodes.</summary>
    // Porządkuje rozgałęzienia: jedno na wyjście, bez łańcuchów rozgałęzień.
    public Diagram NormalizeBranches()
    {
        // Wynik.
        Diagram result = this;
        // Dla każdego elementu, który nie jest rozgałęzieniem…
        foreach (Element source in result.Elements.Where(element => element is not BranchElement).ToArray())
        {
            // …przewody z wyjścia…
            ImmutableArray<Wire> outgoing = result.Wires.Where(wire => wire.From == PortRef.Out(source.Id)).ToImmutableArray();
            // …mniej niż dwa…
            if (outgoing.Length < 2)
            {
                // …dalej.
                continue;
            }

            // …id rozgałęzienia…
            string branchId = NextId("e", result.Elements.Select(element => element.Id));
            // …nazwa…
            string branchName = Naming.NextBranchName(result);
            // …rozgałęzienie obok…
            BranchElement branch = new(branchId, branchName, new GridPoint(checked(source.Position.X + 1), source.Position.Y));
            // …nowe przewody…
            ImmutableArray<Wire>.Builder wires = ImmutableArray.CreateBuilder<Wire>(result.Wires.Length + 1);
            // …dla każdego przewodu…
            foreach (Wire wire in result.Wires)
            {
                // …z wyjścia: teraz z rozgałęzienia…
                wires.Add(wire.From == PortRef.Out(source.Id) ? wire with { From = PortRef.Out(branchId) } : wire);
            }

            // …przewód do rozgałęzienia…
            wires.Add(new Wire(NextId("w", result.Wires.Select(wire => wire.Id)), PortRef.Out(source.Id), PortRef.In(branchId), [], null));
            // …kopia.
            result = result.Copy(elements: result.Elements.Add(branch), wires: wires.ToImmutable());
        }

        // Powtarzamy…
        while (true)
        {
            // …przewód między dwoma rozgałęzieniami…
            Wire? link = result.Wires.FirstOrDefault(wire =>
                result.Elements.FirstOrDefault(element => element.Id == wire.From.ElementId) is BranchElement
                && result.Elements.FirstOrDefault(element => element.Id == wire.To.ElementId) is BranchElement);
            // …brak…
            if (link is null)
            {
                // …gotowe.
                return result;
            }

            // …rodzic…
            string parentId = link.From.ElementId;
            // …dziecko…
            string childId = link.To.ElementId;
            // …przewody dziecka przechodzą na rodzica…
            ImmutableArray<Wire> wires = [.. result.Wires
                .Where(wire => wire.Id != link.Id)
                .Select(wire => wire.From.ElementId == childId ? wire with { From = PortRef.Out(parentId) } : wire)];
            // …bez dziecka…
            ImmutableArray<Element> elements = [.. result.Elements.Where(element => element.Id != childId)];
            // …kopia.
            result = result.Copy(elements: elements, wires: wires);
        }
    }

    // Kopia z podmienionymi częściami.
    private Diagram Copy(
        ImmutableArray<Element>? elements = null,
        ImmutableArray<Wire>? wires = null,
        string? title = null,
        ImmutableDictionary<string, string>? values = null,
        ImmutableArray<DiagramExpectation>? expectations = null) =>
        new(elements ?? Elements, wires ?? Wires, title ?? Title, values ?? Values, expectations ?? Expectations);

    // Miejsce elementu na liście.
    private int IndexOfElement(string elementId)
    {
        // Od początku…
        int index = 0;
        // …dopóki nie znaleziony…
        while (index < Elements.Length && Elements[index].Id != elementId)
        {
            // …dalej.
            index++;
        }

        // Miejsce albo błąd.
        return index < Elements.Length ? index : throw new DiagramException($"Nie znaleziono elementu o Id „{elementId}”.");
    }

    // Element o danym id albo błąd.
    private Element FindElement(string elementId) => Elements.FirstOrDefault(element => element.Id == elementId)
        ?? throw new DiagramException($"Nie znaleziono elementu o Id „{elementId}”.");

    // Sprawdza, czy port ma dany kierunek i istnieje.
    private void EnsurePort(PortRef port, PortDirection direction)
    {
        // Zły kierunek…
        if (port.Direction != direction)
        {
            // …komunikat…
            string message = direction == PortDirection.Input
                ? "Wskazano port wyjściowy zamiast wejściowego."
                : "Wskazano port wejściowy zamiast wyjściowego.";
            // …błąd.
            throw new DiagramException(message);
        }

        // Element.
        Element element = FindElement(port.ElementId);
        // Nie ma portu…
        if (!element.Ports().Any(candidate => candidate.Reference == port))
        {
            // …nazwa kierunku…
            string expected = direction == PortDirection.Input ? "wejściowego" : "wyjściowego";
            // …błąd.
            throw new DiagramException($"Element „{element.Name}” nie ma wskazanego portu {expected}.");
        }
    }

    // Sąsiedzi elementu (następniki albo poprzedniki), bez powtórzeń.
    private ImmutableArray<Element> Neighbours(string elementId, bool successors)
    {
        // Element istnieje.
        _ = FindElement(elementId);
        // Już dodane.
        HashSet<string> seen = [];
        // Wynik.
        ImmutableArray<Element>.Builder result = ImmutableArray.CreateBuilder<Element>();
        // Dla każdego przewodu…
        foreach (Wire wire in Wires)
        {
            // …drugi koniec…
            string candidateId = successors ? wire.To.ElementId : wire.From.ElementId;
            // …ten koniec…
            string currentId = successors ? wire.From.ElementId : wire.To.ElementId;
            // …nasz element i nowy sąsiad…
            if (currentId == elementId && seen.Add(candidateId))
            {
                // …dodajemy.
                result.Add(FindElement(candidateId));
            }
        }

        // Sąsiedzi.
        return result.ToImmutable();
    }

    // Sprawdza, czy nazwa jest wolna.
    private void EnsureNameAvailable(string name, string? exceptId = null)
    {
        // Zajęta przez inny element…
        if (Elements.Any(element => element.Id != exceptId && element.Name == name))
        {
            // …błąd.
            throw new DiagramException($"Nazwa „{name}” jest już używana. Wpisz inną nazwę.");
        }
    }

    // Sprawdza poprawność nazwy.
    private static void ValidateName(string name)
    {
        // Zła nazwa…
        if (!Symbol.TryCreate(name, out _, out string? error))
        {
            // …błąd.
            throw new DiagramException(error!);
        }

        // „s” zarezerwowane…
        if (name == "s")
        {
            // …błąd.
            throw new DiagramException("Nazwa „s” jest zarezerwowana dla zmiennej Laplace’a. Wybierz inną nazwę elementu.");
        }
    }

    // Następne wolne id z przedrostkiem.
    private static string NextId(string prefix, IEnumerable<string> ids)
    {
        // Największy numer.
        int max = 0;
        // Dla każdego id…
        foreach (string id in ids)
        {
            // …przedrostek i liczba…
            if (id.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(id.AsSpan(prefix.Length), out int number))
            {
                // …większy numer.
                max = Math.Max(max, number);
            }
        }

        // Następne id.
        return $"{prefix}{checked(max + 1)}";
    }

    // Sprawdza, czy przewody pasują do elementów.
    private static void EnsureWiresFit(ImmutableArray<Element> elements, ImmutableArray<Wire> wires)
    {
        // Dla każdego przewodu…
        foreach (Wire wire in wires)
        {
            // …źródło…
            Element? source = elements.FirstOrDefault(element => element.Id == wire.From.ElementId);
            // …cel…
            Element? destination = elements.FirstOrDefault(element => element.Id == wire.To.ElementId);
            // …brak elementu albo portu…
            if (source is null || destination is null
                || !source.Ports().Any(port => port.Reference == wire.From)
                || !destination.Ports().Any(port => port.Reference == wire.To))
            {
                // …błąd.
                throw new DiagramException("Nie można zastąpić elementu: podłączony przewód odwołuje się do portu, którego już nie ma.");
            }

            // Wejście z dwoma przewodami…
            if (wires.Count(candidate => candidate.To == wire.To) > 1)
            {
                // …błąd.
                throw new DiagramException("Nie można zastąpić elementu: jego wejście miałoby więcej niż jeden przewód.");
            }

            // Wyjście z dwoma przewodami (poza rozgałęzieniem)…
            if (source is not BranchElement && wires.Count(candidate => candidate.From == wire.From) > 1)
            {
                // …błąd.
                throw new DiagramException("Nie można zastąpić elementu: z jego wyjścia wychodzi więcej niż jeden przewód.");
            }
        }
    }
}
