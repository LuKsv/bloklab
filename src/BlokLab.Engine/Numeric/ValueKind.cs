// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>What a row of the value panel stands for.</summary>
// Rodzaj wpisu w panelu wartości.
public enum ValueKind
{
    /// <summary>A block of the diagram (<c>G1</c>).</summary>
    // Wartość bloku.
    Block,

    /// <summary>A parameter used in values (<c>K_p</c>) that is not a block.</summary>
    // Parametr (litera w wartościach bloków).
    Parameter,
}
