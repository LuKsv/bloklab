// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>An ideal current source j(t): the current from <see cref="CircuitPart.Minus"/> to <see cref="CircuitPart.Plus"/> through the source is given.</summary>
// Źródło prądu j(t).
public sealed record CurrentSourcePart : CircuitPart
{
    /// <summary>A current source pushing its current out of the <paramref name="plus"/> node into the circuit.</summary>
    // Konstruktor: nazwa i węzły (prąd wypływa ze źródła do węzła „+”).
    public CurrentSourcePart(string name, int plus, int minus)
        : base(name, plus, minus)
    {
    }

    /// <inheritdoc/>
    // Polska nazwa rodzaju.
    public override string KindName => "źródło prądu";
}
