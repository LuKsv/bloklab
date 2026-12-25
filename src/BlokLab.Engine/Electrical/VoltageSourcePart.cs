// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>An ideal voltage source e(t): the voltage V(Plus) − V(Minus) is given, the current is whatever the circuit needs.</summary>
// Źródło napięcia e(t).
public sealed record VoltageSourcePart : CircuitPart
{
    /// <summary>A voltage source; the arrow of e(t) points to <paramref name="plus"/>.</summary>
    // Konstruktor: nazwa i węzły (strzałka napięcia w stronę węzła „+”).
    public VoltageSourcePart(string name, int plus, int minus)
        : base(name, plus, minus)
    {
    }

    /// <inheritdoc/>
    // Polska nazwa rodzaju.
    public override string KindName => "źródło napięcia";
}
