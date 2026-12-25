// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// An electrical circuit (ELE-002): two-terminal parts between numbered nodes (0 is the ground), the input (a source) and the
/// output (a voltage or a current). Immutable: every change returns a new circuit. <see cref="Validate"/> lists the mistakes in Polish.
/// </summary>
// Obwód elektryczny: elementy, wejście i wyjście (obiekt niezmienny).
public sealed class Circuit
{
    /// <summary>The ground node.</summary>
    // Numer węzła masy.
    public const int Ground = 0;

    /// <summary>An empty circuit.</summary>
    // Pusty obwód.
    public static Circuit Empty { get; } = new([], null, null);

    // Konstruktor prywatny: obwody powstają przez operacje.
    private Circuit(ImmutableArray<CircuitPart> parts, string? input, CircuitOutput? output)
    {
        // Elementy.
        Parts = parts;
        // Wejście.
        Input = input;
        // Wyjście.
        Output = output;
    }

    /// <summary>The parts in the order they were added.</summary>
    // Elementy w kolejności dodania.
    public ImmutableArray<CircuitPart> Parts { get; }

    /// <summary>The name of the source that is the input, or null for the only source of the circuit.</summary>
    // Nazwa źródła wejściowego (null: jedyne źródło).
    public string? Input { get; }

    /// <summary>The output, or null when not chosen yet.</summary>
    // Wyjście (null, gdy nie wybrano).
    public CircuitOutput? Output { get; }

    /// <summary>The numbers of all nodes, from the smallest.</summary>
    // Numery wszystkich węzłów rosnąco.
    public ImmutableArray<int> Nodes => [.. Parts.SelectMany(part => new[] { part.Plus, part.Minus }).Distinct().Order()];

    /// <summary>The sources (voltage and current), in order.</summary>
    // Źródła w kolejności.
    public ImmutableArray<CircuitPart> Sources => [.. Parts.Where(part => part is VoltageSourcePart or CurrentSourcePart)];

    /// <summary>The source that is the input: the chosen one, or the only one; null when there is none or the choice is unclear.</summary>
    // Źródło wejściowe.
    public CircuitPart? InputSource => Input is not null ? Sources.FirstOrDefault(part => part.Name == Input) : Sources.Length == 1 ? Sources[0] : null;

    /// <summary>A circuit made of the given parts.</summary>
    // Obwód z listy elementów.
    public static Circuit Of(IEnumerable<CircuitPart> parts, CircuitOutput? output = null, string? input = null)
    {
        // Lista musi być podana.
        ArgumentNullException.ThrowIfNull(parts);
        // Elementy bez pustych wpisów.
        ImmutableArray<CircuitPart> list = [.. parts];
        // Pusty wpis to błąd wywołania.
        if (list.Any(part => part is null))
        {
            // Wyjątek.
            throw new ArgumentException("Lista elementów zawiera pusty wpis.", nameof(parts));
        }

        // Nowy obwód.
        return new Circuit(list, input, output);
    }

    /// <summary>The part with the given name, or null.</summary>
    // Element o danej nazwie.
    public CircuitPart? Find(string name) => Parts.FirstOrDefault(part => part.Name == name);

    /// <summary>The circuit with one more part.</summary>
    // Dodaje element.
    public Circuit Add(CircuitPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Nowy obwód z elementem na końcu.
        return new Circuit(Parts.Add(part), Input, Output);
    }

    /// <summary>The circuit without the part (and without the output or the input that named it).</summary>
    // Usuwa element.
    public Circuit Remove(string name)
    {
        // Nazwa musi być podana.
        ArgumentNullException.ThrowIfNull(name);
        // Wyjście znika, gdy wskazywało usunięty element.
        CircuitOutput? output = Output?.Part == name ? null : Output;
        // Wejście też.
        string? input = Input == name ? null : Input;
        // Nowy obwód bez elementu.
        return new Circuit([.. Parts.Where(part => part.Name != name)], input, output);
    }

    /// <summary>The circuit with the part of the same name replaced (e.g. a new value or new nodes).</summary>
    // Zamienia element o tej samej nazwie.
    public Circuit Replace(string name, CircuitPart part)
    {
        // Nazwa musi być podana.
        ArgumentNullException.ThrowIfNull(name);
        // Element też.
        ArgumentNullException.ThrowIfNull(part);
        // Brak elementu to błąd wywołania.
        if (Find(name) is null)
        {
            // Polski komunikat.
            throw new ArgumentException($"W obwodzie nie ma elementu „{name}”.", nameof(name));
        }

        // Wyjście idzie za zmianą nazwy.
        CircuitOutput? output = Output?.Part == name ? Output with { Part = part.Name } : Output;
        // Wejście też.
        string? input = Input == name ? part.Name : Input;
        // Nowy obwód z zamienionym elementem.
        return new Circuit([.. Parts.Select(old => old.Name == name ? part : old)], input, output);
    }

    /// <summary>The circuit with another output.</summary>
    // Zmienia wyjście.
    public Circuit WithOutput(CircuitOutput? output) => new(Parts, Input, output);

    /// <summary>The circuit with another input source.</summary>
    // Zmienia źródło wejściowe.
    public Circuit WithInput(string? input) => new(Parts, input, Output);

    /// <summary>The mistakes that stop the circuit from being solved, in Polish with a hint; empty when the circuit is correct.</summary>
    // Lista błędów obwodu po polsku (pusta, gdy obwód jest poprawny).
    public ImmutableArray<string> Validate()
    {
        // Lista błędów.
        List<string> errors = [];
        // Pusty obwód.
        if (Parts.IsEmpty)
        {
            // Jedyny błąd.
            return ["Obwód jest pusty. Dodaj źródło e(t) i elementy R, L, C."];
        }

        // Powtórzone nazwy, każda raz, w kolejności alfabetycznej.
        foreach (string name in Parts.GroupBy(part => part.Name).Where(group => group.Count() > 1).Select(group => group.Key).Order(StringComparer.Ordinal))
        {
            // Komunikat.
            errors.Add($"Dwa elementy nazywają się „{name}”. Zmień nazwę jednego z nich.");
        }

        // Elementy zwarte (oba końce w tym samym węźle).
        foreach (CircuitPart part in Parts.Where(part => !part.ConnectsTwoNodes))
        {
            // Komunikat.
            errors.Add($"Element „{part.Name}” ma oba końce w tym samym węźle {part.Plus}. Podłącz drugi koniec do innego węzła.");
        }

        // Węzły z jednym końcem elementu (element wisi w powietrzu).
        foreach (int node in Nodes)
        {
            // Elementy dotykające węzła.
            CircuitPart[] touching = [.. Parts.Where(part => part.ConnectsTwoNodes && part.Touches(node))];
            // Tylko jeden.
            if (touching.Length == 1)
            {
                // Komunikat.
                errors.Add($"Węzeł {node} ma tylko jeden przewód: element „{touching[0].Name}” nie zamyka obwodu. Podłącz go albo usuń.");
            }
        }

        // Masa.
        if (!Nodes.Contains(Ground))
        {
            // Komunikat.
            errors.Add("Obwód nie ma masy (węzła 0). Połącz jeden z węzłów z masą.");
        }

        // Elementy odcięte od masy.
        if (Nodes.Contains(Ground))
        {
            // Węzły połączone z masą.
            HashSet<int> reached = Reached(Ground);
            // Każdy element poza nimi.
            foreach (CircuitPart part in Parts.Where(part => !reached.Contains(part.Plus)))
            {
                // Komunikat.
                errors.Add($"Element „{part.Name}” nie jest połączony z resztą obwodu. Połącz go przewodem.");
            }
        }

        // Pętla samych źródeł napięcia.
        if (VoltageSourceLoop() is { } loop)
        {
            // Komunikat.
            errors.Add($"Źródło napięcia „{loop}” zamyka pętlę złożoną z samych źródeł napięcia. Dodaj element w tej pętli albo usuń jedno ze źródeł.");
        }

        // Źródła.
        if (Sources.IsEmpty)
        {
            // Komunikat.
            errors.Add("Obwód nie ma źródła. Dodaj źródło napięcia e(t) albo źródło prądu j(t).");
        }
        // Wejście wskazane, ale nie jest źródłem.
        else if (Input is not null && InputSource is null)
        {
            // Komunikat.
            errors.Add($"Wejście „{Input}” nie jest źródłem tego obwodu. Wybierz jedno ze źródeł: {string.Join(", ", Sources.Select(source => source.Name))}.");
        }
        // Kilka źródeł bez wyboru.
        else if (InputSource is null)
        {
            // Komunikat.
            errors.Add($"Obwód ma kilka źródeł ({string.Join(", ", Sources.Select(source => source.Name))}). Wybierz, które jest wejściem.");
        }

        // Wyjście.
        if (Output is null)
        {
            // Komunikat.
            errors.Add("Nie wybrano wyjścia. Zaznacz napięcie albo prąd elementu, który ma być wyjściem.");
        }
        // Wyjście na elemencie, którego nie ma.
        else if (Output.Kind != OutputKind.NodeVoltage && (Output.Part is null || Find(Output.Part) is null))
        {
            // Komunikat.
            errors.Add($"Wyjście wskazuje element „{Output.Part}”, którego nie ma w obwodzie.");
        }
        // Napięcie między węzłami, których nie ma.
        else if (Output.Kind == OutputKind.NodeVoltage && (!Nodes.Contains(Output.Plus) || !Nodes.Contains(Output.Minus) || Output.Plus == Output.Minus))
        {
            // Komunikat.
            errors.Add($"Wyjście u_{Output.Plus}{Output.Minus} wskazuje węzły, których nie ma w obwodzie albo jeden węzeł dwa razy.");
        }

        // Błędy.
        return [.. errors];
    }

    // Węzły osiągalne od danego węzła po elementach.
    private HashSet<int> Reached(int start)
    {
        // Odwiedzone.
        HashSet<int> reached = [start];
        // Kolejka.
        Queue<int> queue = new([start]);
        // Dopóki są węzły do odwiedzenia.
        while (queue.Count > 0)
        {
            // Następny węzeł.
            int node = queue.Dequeue();
            // Sąsiedzi przez elementy.
            foreach (CircuitPart part in Parts.Where(part => part.Touches(node)))
            {
                // Drugi koniec.
                int other = part.Plus == node ? part.Minus : part.Plus;
                // Nowy węzeł.
                if (reached.Add(other))
                {
                    // Do kolejki.
                    queue.Enqueue(other);
                }
            }
        }

        // Wynik.
        return reached;
    }

    // Pierwsze źródło napięcia, które zamyka pętlę z samych źródeł napięcia (zbiory rozłączne), albo null.
    private string? VoltageSourceLoop()
    {
        // Rodzic każdego węzła w zbiorach rozłącznych.
        Dictionary<int, int> parent = [];
        // Korzeń zbioru.
        int Root(int node)
        {
            // Węzeł bez rodzica jest korzeniem.
            while (parent.TryGetValue(node, out int up) && up != node)
            {
                // W górę.
                node = up;
            }

            // Korzeń.
            return node;
        }

        // Każde źródło napięcia.
        foreach (VoltageSourcePart source in Parts.OfType<VoltageSourcePart>().Where(part => part.ConnectsTwoNodes))
        {
            // Korzenie końców.
            int a = Root(source.Plus);
            // Drugi koniec.
            int b = Root(source.Minus);
            // Już połączone źródłami: pętla.
            if (a == b)
            {
                // Nazwa źródła zamykającego pętlę.
                return source.Name;
            }

            // Łączymy zbiory.
            parent[a] = b;
        }

        // Brak pętli.
        return null;
    }
}
