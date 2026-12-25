// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>The oscillating or hyperbolic factor of a term of a function of time (docs/MATH.md §12, T1–T14, T11, T12).</summary>
// Kształty fali.
public enum WaveShape
{
    /// <summary>No factor: <c>tⁿe^(at)</c>.</summary>
    // Bez fali.
    Plain,

    /// <summary><c>cos ωt</c>.</summary>
    // Cosinus.
    Cosine,

    /// <summary><c>sin ωt</c>.</summary>
    // Sinus.
    Sine,

    /// <summary><c>cosh bt</c>.</summary>
    // Cosinus hiperboliczny.
    HyperbolicCosine,

    /// <summary><c>sinh bt</c>.</summary>
    // Sinus hiperboliczny.
    HyperbolicSine,
}
