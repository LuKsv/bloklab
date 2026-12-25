// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// A two-terminal part of a circuit between two numbered nodes (node 0 is the ground). The voltage of the part is
/// <c>u = V(Plus) − V(Minus)</c> and its current flows inside the part from <see cref="Plus"/> to <see cref="Minus"/>.
/// </summary>
// Element dwukońcówkowy obwodu: nazwa i dwa węzły (wspólna klasa bazowa wszystkich elementów).
public abstract record CircuitPart
{
    /// <summary>Creates a part; the nodes are numbers 0, 1, 2, …</summary>
    // Konstruktor wspólny dla wszystkich elementów.
    protected CircuitPart(string name, int plus, int minus)
    {
        // Nazwa musi być podana.
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        // Węzły nie mogą być ujemne.
        ArgumentOutOfRangeException.ThrowIfNegative(plus);
        // Drugi węzeł też.
        ArgumentOutOfRangeException.ThrowIfNegative(minus);
        // Zapamiętujemy nazwę.
        Name = name;
        // Węzeł „+”.
        Plus = plus;
        // Węzeł „−”.
        Minus = minus;
    }

    /// <summary>The name, e.g. R1, C, e.</summary>
    // Nazwa elementu.
    public string Name { get; init; }

    /// <summary>The node of the plus terminal (the arrow of the voltage points to it).</summary>
    // Węzeł „+”.
    public int Plus { get; init; }

    /// <summary>The node of the minus terminal.</summary>
    // Węzeł „−”.
    public int Minus { get; init; }

    /// <summary>The Polish name of the kind, e.g. „rezystor”.</summary>
    // Polska nazwa rodzaju elementu (każdy rodzaj podaje swoją).
    public abstract string KindName { get; }

    /// <summary>True when the part connects the two nodes (they are different).</summary>
    // Czy element łączy dwa różne węzły.
    public bool ConnectsTwoNodes => Plus != Minus;

    /// <summary>True when the part has the given node at one of its ends.</summary>
    // Czy element dotyka węzła.
    public bool Touches(int node) => Plus == node || Minus == node;
}
