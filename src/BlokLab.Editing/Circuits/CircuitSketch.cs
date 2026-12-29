// Biblioteki: kolekcje niezmienne, algebra, model obwodu i funkcje czasu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>
/// The sketch of a circuit as the student draws it (ELE-016): elements on the grid, straight pieces of wire and ground symbols.
/// The nodes are not written anywhere: <see cref="Nodes"/> finds them from what touches what (an end of a wire, a terminal, a
/// point on a wire), and everything joined to a ground is the node 0. Immutable: every change gives a new sketch.
/// </summary>
// Szkic obwodu: elementy, przewody i masy; węzły wynikają z połączeń.
public sealed record CircuitSketch
{
    /// <summary>The empty sketch.</summary>
    // Pusty szkic.
    public static CircuitSketch Empty { get; } = new();

    /// <summary>The elements (parts and grounds) in the order they were added.</summary>
    // Elementy w kolejności dodania.
    public ImmutableArray<SketchElement> Elements { get; init; } = [];

    /// <summary>The pieces of wire.</summary>
    // Odcinki przewodów.
    public ImmutableArray<SketchWire> Wires { get; init; } = [];

    /// <summary>The forcing of the input source, or null.</summary>
    // Wymuszenie źródła wejściowego.
    public TimeExpr? Forcing { get; init; }

    /// <summary>The initial values of capacitors and inductors.</summary>
    // Warunki początkowe.
    public ImmutableSortedDictionary<string, RationalFunction> InitialValues { get; init; } = ImmutableSortedDictionary<string, RationalFunction>.Empty;

    /// <summary>What to compute.</summary>
    // Co policzyć.
    public CircuitQuestion Questions { get; init; } = CircuitQuestion.Equation | CircuitQuestion.Transfer;

    /// <summary>The name of the input source, or null for the only source.</summary>
    // Nazwa źródła wejściowego.
    public string? Input { get; init; }

    /// <summary>The output, or null.</summary>
    // Wyjście.
    public CircuitOutput? Output { get; init; }

    /// <summary>For a voltage between nodes: a point of the plus node and a point of the minus node.</summary>
    // Dla napięcia między węzłami: punkty obu węzłów.
    public (LayoutPoint Plus, LayoutPoint Minus)? OutputNodes { get; init; }

    /// <summary>The parts of the circuit (without grounds).</summary>
    // Elementy obwodu bez mas.
    public IEnumerable<SketchPart> Parts => Elements.OfType<SketchPart>();

    /// <summary>The element with the name, or null.</summary>
    // Element o nazwie.
    public SketchElement? Find(string name) => Elements.FirstOrDefault(element => element.Name == name);

    /// <summary>The place of a terminal, or null when there is no such element or pin.</summary>
    // Położenie końcówki.
    public LayoutPoint? PointOf(SketchTerminal terminal) =>
        // Element i numer końcówki w zakresie.
        Find(terminal.Element) is { } element && terminal.Pin >= 0 && terminal.Pin < element.Terminals.Length ? element.Terminals[terminal.Pin] : null;

    /// <summary>The next free id of a wire.</summary>
    // Następny wolny numer przewodu.
    public int NextWireId => Wires.Select(wire => wire.Id).DefaultIfEmpty(0).Max() + 1;

    /// <summary>
    /// The sketch of a task: the parts where <see cref="CircuitLayout"/> puts them, its wires and a ground on the bottom rail.
    /// </summary>
    // Szkic zadania z automatycznego rysunku.
    public static CircuitSketch Of(CircuitTask task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Automatyczny rysunek.
        CircuitLayout layout = CircuitLayout.Of(task.Circuit);
        // Elementy z położeniami i obrotami.
        List<SketchElement> elements = [.. layout.Parts.Select(placed => (SketchElement)new SketchPart(placed.Part, placed.Center, SketchPart.RotationOf(placed.Orientation, placed.PlusFirst)))];
        // Masa na dolnej szynie.
        if (layout.GroundAt is { } ground)
        {
            // Symbol masy.
            elements.Add(new SketchGround("G1", ground));
        }

        // Odcinki przewodów z numerami.
        ImmutableArray<SketchWire> wires = [.. layout.Wires.Select((wire, index) => new SketchWire(index + 1, wire.From, wire.To))];
        // Dla napięcia między węzłami: punkty obu węzłów.
        (LayoutPoint, LayoutPoint)? outputNodes = null;
        // Wyjście między węzłami.
        if (task.Circuit.Output is { Kind: OutputKind.NodeVoltage } output && PointOfNode(layout, output.Plus) is { } plus && PointOfNode(layout, output.Minus) is { } minus)
        {
            // Para punktów.
            outputNodes = (plus, minus);
        }

        // Szkic.
        return new CircuitSketch
        {
            // Elementy.
            Elements = [.. elements],
            // Przewody.
            Wires = wires,
            // Wymuszenie.
            Forcing = task.Forcing,
            // Warunki początkowe.
            InitialValues = task.InitialValues,
            // Pytania.
            Questions = task.Questions,
            // Wejście.
            Input = task.Circuit.Input,
            // Wyjście.
            Output = task.Circuit.Output,
            // Punkty węzłów wyjścia.
            OutputNodes = outputNodes,
        };
    }

    /// <summary>
    /// The nodes of the terminals: everything that touches is one node; a node joined to a ground is 0 (without a ground: the
    /// minus of the input source); the others are 1, 2, … in the order of the parts and their pins.
    /// </summary>
    // Numery węzłów końcówek z połączeń.
    public ImmutableDictionary<SketchTerminal, int> Nodes() => Connect().Terminals;

    /// <summary>The node of a point of the drawing (a terminal or a point on a wire), or null when nothing is there.</summary>
    // Numer węzła punktu rysunku.
    public int? NodeAt(LayoutPoint point) => Connect().NodeOf(point);

    // Połączenia: węzły końcówek i węzeł dowolnego punktu.
    private (ImmutableDictionary<SketchTerminal, int> Terminals, Func<LayoutPoint, int?> NodeOf) Connect()
    {
        // Wszystkie punkty: końcówki i końce przewodów.
        List<LayoutPoint> points = [.. Elements.SelectMany(element => element.Terminals).Concat(Wires.SelectMany(wire => new[] { wire.From, wire.To })).Distinct()];
        // Zbiory rozłączne: punkt → rodzic.
        Dictionary<LayoutPoint, LayoutPoint> parent = points.ToDictionary(point => point, point => point);
        // Korzeń zbioru (ze skracaniem ścieżek).
        LayoutPoint Root(LayoutPoint point)
        {
            // Idziemy do korzenia.
            while (parent[point] != point)
            {
                // Skrót o jeden poziom.
                parent[point] = parent[parent[point]];
                // Wyżej.
                point = parent[point];
            }

            // Korzeń.
            return point;
        }

        // Łączy dwa zbiory.
        void Join(LayoutPoint first, LayoutPoint second) => parent[Root(first)] = Root(second);
        // Każdy przewód łączy swoje końce i każdy punkt, który na nim leży.
        foreach (SketchWire wire in Wires)
        {
            // Końce.
            Join(wire.From, wire.To);
            // Punkty na odcinku (rozgałęzienia i końcówki).
            foreach (LayoutPoint point in points.Where(wire.Contains))
            {
                // Ten sam węzeł.
                Join(point, wire.From);
            }
        }

        // Korzenie połączone z masą (masa bez połączeń się nie liczy).
        HashSet<LayoutPoint> grounds = [.. Elements.OfType<SketchGround>().Where(ground => IsConnected(ground.Center)).Select(ground => Root(ground.Center))];
        // Bez masy: końcówka „−” źródła wejściowego.
        if (grounds.Count == 0 && InputPart() is { } source)
        {
            // Węzeł 0.
            grounds.Add(Root(source.Minus));
        }

        // Numery korzeni.
        Dictionary<LayoutPoint, int> numbers = [];
        // Wynik.
        ImmutableDictionary<SketchTerminal, int>.Builder nodes = ImmutableDictionary.CreateBuilder<SketchTerminal, int>();
        // Elementy w kolejności, końcówki w kolejności.
        foreach (SketchElement element in Elements)
        {
            // Każda końcówka.
            for (int pin = 0; pin < element.Terminals.Length; pin++)
            {
                // Korzeń końcówki.
                LayoutPoint root = Root(element.Terminals[pin]);
                // Masa albo kolejny numer.
                if (!numbers.TryGetValue(root, out int node))
                {
                    // Nowy numer.
                    node = grounds.Contains(root) ? Circuit.Ground : numbers.Values.Where(value => value > 0).DefaultIfEmpty(0).Max() + 1;
                    // Zapamiętujemy.
                    numbers[root] = node;
                }

                // Węzeł końcówki.
                nodes[new SketchTerminal(element.Name, pin)] = node;
            }
        }

        // Numer węzła dowolnego punktu: punkt na przewodzie albo końcówka.
        int? NodeOf(LayoutPoint point)
        {
            // Punkt na przewodzie zastępujemy końcem przewodu.
            LayoutPoint? known = parent.ContainsKey(point) ? point : Wires.FirstOrDefault(wire => wire.Contains(point))?.From;
            // Numer korzenia, gdy jest.
            return known is { } found && numbers.TryGetValue(Root(found), out int node) ? node : null;
        }

        // Węzły i wyszukiwanie.
        return (nodes.ToImmutable(), NodeOf);

        // Czy punkt dotyka czegoś poza sobą.
        bool IsConnected(LayoutPoint point) => Wires.Any(wire => wire.Contains(point)) || Elements.OfType<SketchPart>().Any(part => part.Terminals.Contains(point));
    }

    /// <summary>The circuit of the sketch: the parts with the nodes from <see cref="Nodes"/>, the input and the output.</summary>
    // Obwód ze szkicu.
    public Circuit ToCircuit()
    {
        // Połączenia.
        (ImmutableDictionary<SketchTerminal, int> nodes, Func<LayoutPoint, int?> nodeOf) = Connect();
        // Elementy z numerami węzłów.
        IEnumerable<CircuitPart> parts = Parts.Select(part => part.Part with { Plus = nodes[new(part.Name, 0)], Minus = nodes[new(part.Name, 1)] });
        // Wyjście: elementu, który jest, albo między węzłami, które są.
        CircuitOutput? output = Output switch
        {
            // Napięcie między węzłami z punktów.
            { Kind: OutputKind.NodeVoltage } when OutputNodes is var (plus, minus) && nodeOf(plus) is { } a && nodeOf(minus) is { } b => CircuitOutput.Between(a, b),
            // Napięcie między węzłami bez punktów: zostaje.
            { Kind: OutputKind.NodeVoltage } when OutputNodes is null => Output,
            // Wyjście na elemencie, który jest.
            { Part: { } name } when Find(name) is SketchPart => Output,
            // Inaczej brak.
            _ => null,
        };
        // Wejście, gdy źródło jest.
        string? input = Input is not null && Find(Input) is SketchPart ? Input : null;
        // Obwód; w jednym oczku napięcia elementów zgodne z obiegiem (rysunek nie ustala strzałek, ELE-022).
        return CircuitLoopTransfer.AlongTheLoop(Circuit.Of(parts, output, input));
    }

    /// <summary>The task of the sketch: the circuit with the forcing, the initial values and the questions.</summary>
    // Zadanie ze szkicu.
    public CircuitTask ToTask()
    {
        // Obwód.
        Circuit circuit = ToCircuit();
        // Warunki tylko dla elementów, które są.
        ImmutableSortedDictionary<string, RationalFunction> initials = InitialValues.Where(pair => circuit.Find(pair.Key) is not null).ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value);
        // Zadanie.
        return new CircuitTask(circuit, Forcing, initials, Questions);
    }

    // Źródło wejściowe szkicu: wskazane albo pierwsze.
    private SketchPart? InputPart() =>
        // Wskazane.
        Parts.FirstOrDefault(part => part.Name == Input && part.Part is VoltageSourcePart or CurrentSourcePart)
        // Pierwsze źródło.
        ?? Parts.FirstOrDefault(part => part.Part is VoltageSourcePart or CurrentSourcePart);

    // Punkt węzła na rysunku: końcówka elementu w tym węźle.
    private static LayoutPoint? PointOfNode(CircuitLayout layout, int node)
    {
        // Każdy element.
        foreach (PlacedPart placed in layout.Parts)
        {
            // Końcówka „+”.
            if (placed.Part.Plus == node)
            {
                // Jej punkt.
                return placed.PlusFirst ? placed.First : placed.Second;
            }

            // Końcówka „−”.
            if (placed.Part.Minus == node)
            {
                // Jej punkt.
                return placed.PlusFirst ? placed.Second : placed.First;
            }
        }

        // Brak.
        return null;
    }
}
