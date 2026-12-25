// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>A resistor: <c>Z = R</c>.</summary>
// Rezystor (dziedziczy po CircuitElement).
public sealed record Resistor : CircuitElement
{
    /// <summary>A resistor named <paramref name="name"/> (for example R1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    // Tworzy element z nazwą i wartością (bez wartości: litera z nazwy).
    public Resistor(string name, RationalFunction? value = null)
    {
        // Zapamiętujemy nazwę.
        Name = name;
        // Wartość podana albo symbol nazwy.
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    // Nazwa elementu.
    public string Name { get; }

    /// <summary>The resistance (a number, or the symbol of the name).</summary>
    // Wartość elementu.
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    // Impedancja R. (nadpisuje metodę klasy bazowej).
    public override RationalFunction Impedance => Value;

    /// <inheritdoc/>
    // Opis to nazwa.
    public override string Describe() => Name;
}
