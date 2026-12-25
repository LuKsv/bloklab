// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A kondensator: <c>Z = 1/(sC)</c>, <c>i = C·du/dt</c>.</summary>
// Kondensator: impedancja 1/(sC).
public sealed record CapacitorPart : PassivePart
{
    /// <summary>A kondensator between two nodes; without a value it stays the symbol of its name.</summary>
    // Konstruktor: nazwa, węzły i wartość (opcjonalna).
    public CapacitorPart(string name, int plus, int minus, RationalFunction? value = null)
        : base(name, plus, minus, value)
    {
    }

    /// <inheritdoc/>
    // Polska nazwa rodzaju.
    public override string KindName => "kondensator";

    /// <inheritdoc/>
    // Impedancja operatorowa.
    public override RationalFunction Impedance => RationalFunction.One / (RationalFunction.Of(Symbol.S) * Value);
}
