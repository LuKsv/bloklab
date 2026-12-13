using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>A capacitor: <c>Z = 1/(sC)</c>.</summary>
public sealed record Capacitor : CircuitElement
{
    /// <summary>A capacitor named <paramref name="name"/> (for example C1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    public Capacitor(string name, RationalFunction? value = null)
    {
        Name = name;
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    public string Name { get; }

    /// <summary>The capacitance (a number, or the symbol of the name).</summary>
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    public override RationalFunction Impedance => RationalFunction.One / (RationalFunction.Of(Symbol.S) * Value);

    /// <inheritdoc/>
    public override string Describe() => Name;
}
