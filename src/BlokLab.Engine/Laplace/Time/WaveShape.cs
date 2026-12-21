namespace BlokLab.Engine.Laplace.Time;

/// <summary>The oscillating or hyperbolic factor of a term of a function of time (docs/MATH.md §12, T1–T14, T11, T12).</summary>
public enum WaveShape
{
    /// <summary>No factor: <c>tⁿe^(at)</c>.</summary>
    Plain,

    /// <summary><c>cos ωt</c>.</summary>
    Cosine,

    /// <summary><c>sin ωt</c>.</summary>
    Sine,

    /// <summary><c>cosh bt</c>.</summary>
    HyperbolicCosine,

    /// <summary><c>sinh bt</c>.</summary>
    HyperbolicSine,
}
