// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The node-potential equations of a circuit in the operator form (ELE-004), for the input source equal to 1 (so every
/// unknown is a transfer function) and the other sources equal to 0. A voltage source with a path of voltage sources to the
/// ground fixes the potential of its node (<c>eliminate</c>); any other voltage source adds its current as an unknown
/// (modified nodal analysis). Signs: a part's voltage is V(plus) − V(minus), the current of a passive part flows from plus to
/// minus, a current source drives its current into the plus node, the current of a voltage source leaves its plus terminal.
/// </summary>
// Równania potencjałów węzłowych obwodu (dla wejścia równego 1).
public sealed class CircuitNodalSystem
{
    // Potencjały znane (masa i węzły ustalone źródłami napięcia).
    private readonly ImmutableSortedDictionary<int, RationalFunction> _fixed;

    // Rozwiązanie: wartości niewiadomych.
    private readonly ImmutableArray<RationalFunction> _solution;

    // Konstruktor prywatny: układ powstaje w Build.
    private CircuitNodalSystem(Circuit circuit, ImmutableSortedDictionary<int, RationalFunction> known, ImmutableArray<int> nodes, ImmutableArray<VoltageSourcePart> currents, RationalMatrix matrix, ImmutableArray<RationalFunction> right)
    {
        // Obwód.
        Circuit = circuit;
        // Potencjały znane.
        _fixed = known;
        // Węzły o nieznanym potencjale.
        UnknownNodes = nodes;
        // Źródła z nieznanym prądem.
        UnknownCurrents = currents;
        // Macierz układu.
        Matrix = matrix;
        // Prawa strona.
        Right = right;
        // Wyznacznik.
        Determinant = matrix.Determinant();
        // Układ osobliwy nie ma rozwiązania.
        if (Determinant.IsZero)
        {
            // Polski komunikat.
            throw new ArgumentException("Równania węzłowe nie mają jednego rozwiązania: któryś węzeł nie ma połączenia przez elementy z resztą obwodu albo prąd źródła nie ma drogi. Sprawdź połączenia.");
        }

        // Rozwiązanie wzorem Cramera.
        _solution = [.. Enumerable.Range(0, Size).Select(column => Replaced(column).Determinant() / Determinant)];
    }

    /// <summary>The circuit.</summary>
    // Obwód.
    public Circuit Circuit { get; }

    /// <summary>The nodes with an unknown potential, in order: the first unknowns.</summary>
    // Węzły o nieznanym potencjale (pierwsze niewiadome).
    public ImmutableArray<int> UnknownNodes { get; }

    /// <summary>The voltage sources whose current is an unknown: the last unknowns.</summary>
    // Źródła napięcia z nieznanym prądem (ostatnie niewiadome).
    public ImmutableArray<VoltageSourcePart> UnknownCurrents { get; }

    /// <summary>The matrix of the system (admittances, ±1 for the currents of the sources).</summary>
    // Macierz układu.
    public RationalMatrix Matrix { get; }

    /// <summary>The right-hand side for the input equal to 1.</summary>
    // Prawa strona dla wejścia równego 1.
    public ImmutableArray<RationalFunction> Right { get; }

    /// <summary>The determinant of the matrix (not zero).</summary>
    // Wyznacznik macierzy.
    public RationalFunction Determinant { get; }

    /// <summary>The number of unknowns.</summary>
    // Liczba niewiadomych.
    public int Size => UnknownNodes.Length + UnknownCurrents.Length;

    /// <summary>The known potentials (the ground and the nodes fixed by voltage sources), for the input equal to 1.</summary>
    // Potencjały znane.
    public ImmutableSortedDictionary<int, RationalFunction> Fixed => _fixed;

    /// <summary>The unknowns for the input equal to 1, in order.</summary>
    // Wartości niewiadomych.
    public ImmutableArray<RationalFunction> Solution => _solution;

    /// <summary>The equations of a circuit; <paramref name="eliminate"/> fixes the potentials set by grounded voltage sources.</summary>
    // Buduje równania węzłowe obwodu.
    public static CircuitNodalSystem Build(Circuit circuit, bool eliminate = true)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Źródło wejściowe musi być znane.
        CircuitPart input = circuit.InputSource ?? throw new ArgumentException("Obwód nie ma jednego źródła wejściowego. Wybierz, które źródło jest wejściem.", nameof(circuit));
        // Wartość źródła: 1 dla wejścia, 0 dla pozostałych.
        RationalFunction Value(CircuitPart part) => part.Name == input.Name ? RationalFunction.One : RationalFunction.Zero;
        // Potencjały znane: masa.
        SortedDictionary<int, RationalFunction> known = new() { [Circuit.Ground] = RationalFunction.Zero };
        // Źródła napięcia.
        List<VoltageSourcePart> sources = [.. circuit.Parts.OfType<VoltageSourcePart>()];
        // Ustalamy potencjały przez źródła połączone z masą.
        while (eliminate && sources.FirstOrDefault(source => known.ContainsKey(source.Plus) || known.ContainsKey(source.Minus)) is { } source)
        {
            // Minus znany: plus o napięcie źródła wyżej.
            if (known.TryGetValue(source.Minus, out RationalFunction? minus) && !known.ContainsKey(source.Plus))
            {
                // Potencjał plusa.
                known[source.Plus] = minus + Value(source);
            }
            // Plus znany: minus niżej.
            else if (known.TryGetValue(source.Plus, out RationalFunction? plus) && !known.ContainsKey(source.Minus))
            {
                // Potencjał minusa.
                known[source.Minus] = plus - Value(source);
            }

            // Źródło obsłużone.
            sources.Remove(source);
        }

        // Węzły o nieznanym potencjale.
        ImmutableArray<int> nodes = [.. circuit.Nodes.Where(node => !known.ContainsKey(node))];
        // Liczba niewiadomych.
        int size = nodes.Length + sources.Count;
        // Indeks węzła wśród niewiadomych (−1 dla znanego).
        int Index(int node) => nodes.IndexOf(node);
        // Współczynniki.
        RationalFunction[,] a = new RationalFunction[size, size];
        // Prawa strona.
        RationalFunction[] b = new RationalFunction[size];
        // Zera na start.
        for (int row = 0; row < size; row++)
        {
            // Prawa strona.
            b[row] = RationalFunction.Zero;
            // Wiersz macierzy.
            for (int column = 0; column < size; column++)
            {
                // Zero.
                a[row, column] = RationalFunction.Zero;
            }
        }

        // Elementy bierne: admitancje w równaniach węzłów.
        foreach (PassivePart part in circuit.Parts.OfType<PassivePart>())
        {
            // Admitancja.
            RationalFunction y = part.Impedance.Inverse();
            // Oba kierunki: węzeł i jego sąsiad.
            foreach ((int node, int other) in new[] { (part.Plus, part.Minus), (part.Minus, part.Plus) })
            {
                // Tylko węzły z równaniem.
                if (Index(node) is var row and >= 0)
                {
                    // Przekątna.
                    a[row, row] += y;
                    // Sąsiad nieznany: poza przekątną.
                    if (Index(other) is var column and >= 0)
                    {
                        // Minus admitancja.
                        a[row, column] -= y;
                    }
                    // Sąsiad znany: na prawą stronę.
                    else
                    {
                        // Admitancja razy znany potencjał.
                        b[row] += y * known[other];
                    }
                }
            }
        }

        // Źródła prądu: prąd wpływa do plusa.
        foreach (CurrentSourcePart part in circuit.Parts.OfType<CurrentSourcePart>())
        {
            // Węzeł plusa.
            if (Index(part.Plus) is var plus and >= 0)
            {
                // Prąd wpływający.
                b[plus] += Value(part);
            }

            // Węzeł minusa.
            if (Index(part.Minus) is var minus and >= 0)
            {
                // Prąd wypływający.
                b[minus] -= Value(part);
            }
        }

        // Źródła napięcia z nieznanym prądem.
        for (int k = 0; k < sources.Count; k++)
        {
            // Wiersz i kolumna prądu.
            int current = nodes.Length + k;
            // Źródło.
            VoltageSourcePart source = sources[k];
            // Prąd wpływa do węzła plusa…
            if (Index(source.Plus) is var plus and >= 0)
            {
                // …więc w sumie prądów wypływających ma minus.
                a[plus, current] -= RationalFunction.One;
                // Równanie źródła: +V(plus).
                a[current, plus] += RationalFunction.One;
            }
            // Plus znany.
            else
            {
                // Na prawą stronę.
                b[current] -= known[source.Plus];
            }

            // …i wypływa z węzła minusa.
            if (Index(source.Minus) is var minus and >= 0)
            {
                // Plus w sumie wypływających.
                a[minus, current] += RationalFunction.One;
                // Równanie źródła: −V(minus).
                a[current, minus] -= RationalFunction.One;
            }
            // Minus znany.
            else
            {
                // Na prawą stronę.
                b[current] += known[source.Minus];
            }

            // Napięcie źródła.
            b[current] += Value(source);
        }

        // Macierz.
        RationalMatrix matrix = new(Enumerable.Range(0, size).Select(row => Enumerable.Range(0, size).Select(column => a[row, column])));
        // Układ.
        return new CircuitNodalSystem(circuit, known.ToImmutableSortedDictionary(), nodes, [.. sources], matrix, [.. b]);
    }

    /// <summary>The matrix with the column replaced by the right-hand side (Cramer).</summary>
    // Macierz z kolumną zastąpioną prawą stroną.
    public RationalMatrix Replaced(int column) =>
        new(Enumerable.Range(0, Size).Select(row => Enumerable.Range(0, Size).Select(other => other == column ? Right[row] : Matrix[row, other])));

    /// <summary>The potential of a node for the input equal to 1.</summary>
    // Potencjał węzła.
    public RationalFunction Potential(int node) =>
        _fixed.TryGetValue(node, out RationalFunction? value) ? value : UnknownNodes.IndexOf(node) is var index and >= 0 ? _solution[index] : RationalFunction.Zero;

    /// <summary>The output of the circuit for the input equal to 1, that is the transfer function; null when it needs the current of an eliminated source.</summary>
    // Wyjście obwodu dla wejścia 1 (transmitancja).
    public RationalFunction? Output(CircuitOutput output)
    {
        // Wyjście musi być podane.
        ArgumentNullException.ThrowIfNull(output);
        // Napięcie między węzłami.
        if (output.Kind == OutputKind.NodeVoltage)
        {
            // Różnica potencjałów.
            return Potential(output.Plus) - Potential(output.Minus);
        }

        // Element wyjścia.
        CircuitPart part = Circuit.Find(output.Part ?? string.Empty) ?? throw new ArgumentException($"W obwodzie nie ma elementu „{output.Part}”.", nameof(output));
        // Napięcie elementu.
        RationalFunction voltage = Potential(part.Plus) - Potential(part.Minus);
        // Napięcie albo prąd zależnie od rodzaju.
        return (output.Kind, part) switch
        {
            // Napięcie.
            (OutputKind.PartVoltage, _) => voltage,
            // Prąd elementu biernego z prawa Ohma.
            (_, PassivePart passive) => voltage / passive.Impedance,
            // Prąd źródła prądu: jego wartość.
            (_, CurrentSourcePart) => part.Name == Circuit.InputSource?.Name ? RationalFunction.One : RationalFunction.Zero,
            // Prąd źródła napięcia: niewiadoma albo brak (źródło wyeliminowane).
            _ => UnknownCurrents.IndexOf((VoltageSourcePart)part) is var index and >= 0 ? _solution[UnknownNodes.Length + index] : null,
        };
    }
}
