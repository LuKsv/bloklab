// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A passive part (R, L or C) with a value: a number, or the symbol of its name when no number is given.</summary>
// Element bierny z wartością i impedancją operatorową.
public abstract record PassivePart : CircuitPart
{
    /// <summary>Creates a passive part; without a value the value is the symbol of the name (R1, C).</summary>
    // Konstruktor elementu biernego.
    protected PassivePart(string name, int plus, int minus, RationalFunction? value)
        : base(name, plus, minus)
    {
        // Wartość podana albo symbol nazwy.
        Value = value ?? SymbolOf(name);
        // Zero jako wartość to błąd (zwarcie albo przerwa, nie element).
        if (Value.IsZero)
        {
            // Polski komunikat.
            throw new ArgumentException($"Wartość elementu „{name}” nie może być równa zero.", nameof(value));
        }
    }

    /// <summary>The value: resistance in Ω, inductance in H or capacitance in F.</summary>
    // Wartość elementu.
    public RationalFunction Value { get; init; }

    /// <summary>The operator impedance at zero initial conditions: R, sL or 1/(sC).</summary>
    // Impedancja operatorowa (każdy rodzaj liczy swoją: polimorfizm).
    public abstract RationalFunction Impedance { get; }

    /// <summary>The symbol of a name, or a Polish message when the name is not a valid symbol.</summary>
    // Symbol z nazwy elementu.
    protected static RationalFunction SymbolOf(string name) =>
        Symbol.TryCreate(name, out Symbol? symbol, out string? error)
            ? RationalFunction.Of(symbol)
            : throw new ArgumentException($"Nazwa „{name}” nie może być symbolem wartości: {error} Podaj wartość liczbową albo zmień nazwę.", nameof(name));
}
