// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>An inductor: <c>Z = sL</c>.</summary>
// Cewka (dziedziczy po CircuitElement).
public sealed record Inductor : CircuitElement
{
    /// <summary>An inductor named <paramref name="name"/> (for example L1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    // Tworzy element z nazwą i wartością (bez wartości: litera z nazwy).
    public Inductor(string name, RationalFunction? value = null)
    {
        // Zapamiętujemy nazwę.
        Name = name;
        // Wartość podana albo symbol nazwy.
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    // Nazwa elementu.
    public string Name { get; }

    /// <summary>The inductance (a number, or the symbol of the name).</summary>
    // Wartość elementu.
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    // Impedancja sL. (nadpisuje metodę klasy bazowej).
    public override RationalFunction Impedance => RationalFunction.Of(Symbol.S) * Value;

    /// <inheritdoc/>
    // Opis to nazwa.
    public override string Describe() => Name;
}
