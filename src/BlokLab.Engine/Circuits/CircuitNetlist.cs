// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>
/// A voltage divider as a list of branches between numbered nodes: node 0 is the ground, node 1 the input (the source voltage),
/// node 2 the output, and every junction inside a series connection gets the next number.
/// </summary>
// Lista gałęzi obwodu z numerami węzłów (do metody węzłowej).
public sealed class CircuitNetlist
{
    /// <summary>The ground.</summary>
    // Numery węzłów: masa, wejście i wyjście.
    public const int Ground = 0;

    /// <summary>The node of the source.</summary>
    // Węzeł źródła (wejście).
    public const int Input = 1;

    /// <summary>The node where the output voltage is taken.</summary>
    // Węzeł napięcia wyjściowego.
    public const int Output = 2;

    // Konstruktor prywatny.
    private CircuitNetlist(ImmutableArray<CircuitBranch> branches, int nodeCount)
    {
        // Zapamiętujemy gałęzie.
        Branches = branches;
        // Zapamiętujemy liczbę węzłów.
        NodeCount = nodeCount;
    }

    /// <summary>The branches in the order of the circuit: the series arm first, then the shunt arm.</summary>
    // Gałęzie.
    public ImmutableArray<CircuitBranch> Branches { get; }

    /// <summary>The number of nodes, ground included.</summary>
    // Liczba węzłów.
    public int NodeCount { get; }

    /// <summary>The nodes whose voltage is unknown (not the ground and not the input), in increasing order.</summary>
    // Węzły o nieznanym napięciu (od wyjścia w górę).
    public ImmutableArray<int> Unknowns => [.. Enumerable.Range(Output, NodeCount - Output)];

    /// <summary>Expands the arms of a divider into branches: the series arm from the input to the output, the shunt arm from the output to the ground.</summary>
    // Rozpisuje dzielnik na gałęzie.
    public static CircuitNetlist From(DividerCircuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Gałęzie.
        List<CircuitBranch> branches = [];
        // Numer następnego węzła.
        int next = Output + 1;
        // Ramię szeregowe między wejściem a wyjściem.
        Expand(circuit.Series, Input, Output);
        // Ramię poprzeczne między wyjściem a masą.
        Expand(circuit.Shunt, Output, Ground);
        // Gotowa lista.
        return new CircuitNetlist([.. branches], next);

        // Rozpisuje element między dwoma węzłami.
        void Expand(CircuitElement element, int a, int b)
        {
            // Zależnie od rodzaju elementu.
            switch (element)
            {
                // Szeregowe.
                case SeriesConnection series:
                    // Nowy węzeł w środku.
                    int middle = next++;
                    // Lewa część do środka.
                    Expand(series.Left, a, middle);
                    // Prawa część od środka.
                    Expand(series.Right, middle, b);
                    // Koniec przypadku.
                    break;
                // Równoległe.
                case ParallelConnection parallel:
                    // Lewa część między tymi samymi węzłami.
                    Expand(parallel.Left, a, b);
                    // Prawa część też.
                    Expand(parallel.Right, a, b);
                    // Koniec przypadku.
                    break;
                // Pojedynczy element.
                default:
                    // Gałąź z admitancją.
                    branches.Add(new CircuitBranch(element.Describe(), a, b, element.Admittance));
                    // Koniec przypadku.
                    break;
            }
        }
    }
}
