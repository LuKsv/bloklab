// Biblioteka algebry.
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A rezystor: <c>Z = R</c>, <c>u = R·i</c>.</summary>
// Rezystor: impedancja R.
public sealed record ResistorPart : PassivePart
{
    /// <summary>A rezystor between two nodes; without a value it stays the symbol of its name.</summary>
    // Konstruktor: nazwa, węzły i wartość (opcjonalna).
    public ResistorPart(string name, int plus, int minus, RationalFunction? value = null)
        : base(name, plus, minus, value)
    {
    }

    /// <inheritdoc/>
    // Polska nazwa rodzaju.
    public override string KindName => "rezystor";

    /// <inheritdoc/>
    // Impedancja operatorowa.
    public override RationalFunction Impedance => Value;
}
