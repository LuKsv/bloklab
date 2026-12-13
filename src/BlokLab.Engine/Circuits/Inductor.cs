using BlokLab.Algebra;

namespace BlokLab.Engine.Circuits;

/// <summary>An inductor: <c>Z = sL</c>.</summary>
public sealed record Inductor : CircuitElement
{
    /// <summary>An inductor named <paramref name="name"/> (for example L1); without a value it stays a symbol.</summary>
    /// <exception cref="ArgumentException">The name is not a valid symbol or the value is zero.</exception>
    public Inductor(string name, RationalFunction? value = null)
    {
        Name = name;
        Value = ValueOf(name, value);
    }

    /// <summary>The name of the element.</summary>
    public string Name { get; }

    /// <summary>The inductance (a number, or the symbol of the name).</summary>
    public RationalFunction Value { get; }

    /// <inheritdoc/>
    public override RationalFunction Impedance => RationalFunction.Of(Symbol.S) * Value;

    /// <inheritdoc/>
    public override string Describe() => Name;
}
