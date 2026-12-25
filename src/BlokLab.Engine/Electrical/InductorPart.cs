// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A cewka: <c>Z = sL</c>, <c>u = L·di/dt</c>.</summary>
// Cewka: impedancja sL.
public sealed record InductorPart : PassivePart
{
    /// <summary>A cewka between two nodes; without a value it stays the symbol of its name.</summary>
    // Konstruktor: nazwa, węzły i wartość (opcjonalna).
    public InductorPart(string name, int plus, int minus, RationalFunction? value = null)
        : base(name, plus, minus, value)
    {
    }

    /// <inheritdoc/>
    // Polska nazwa rodzaju.
    public override string KindName => "cewka";

    /// <inheritdoc/>
    // Impedancja operatorowa.
    public override RationalFunction Impedance => RationalFunction.Of(Symbol.S) * Value;
}
