using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>A resistor: <c>Z = R</c>.</summary>
public sealed record Resistor : CircuitElement
{
    /// <summary>A resistor named <paramref name="name"/> (for example R1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    public Resistor(string name, RationalFunction? value = null)
    {
        Name = name;
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    public string Name { get; }

    /// <summary>The resistance (a number, or the symbol of the name).</summary>
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    public override RationalFunction Impedance => Value;

    /// <inheritdoc/>
    public override string Describe() => Name;
}
