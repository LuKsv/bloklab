// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>A capacitor: <c>Z = 1/(sC)</c>.</summary>
// Kondensator (dziedziczy po CircuitElement).
public sealed record Capacitor : CircuitElement
{
    /// <summary>A capacitor named <paramref name="name"/> (for example C1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    // Tworzy element z nazwą i wartością (bez wartości: litera z nazwy).
    public Capacitor(string name, RationalFunction? value = null)
    {
        // Zapamiętujemy nazwę.
        Name = name;
        // Wartość podana albo symbol nazwy.
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    // Nazwa elementu.
    public string Name { get; }

    /// <summary>The capacitance (a number, or the symbol of the name).</summary>
    // Wartość elementu.
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    // Impedancja 1/(sC). (nadpisuje metodę klasy bazowej).
    public override RationalFunction Impedance => RationalFunction.One / (RationalFunction.Of(Symbol.S) * Value);

    /// <inheritdoc/>
    // Opis to nazwa.
    public override string Describe() => Name;
}
