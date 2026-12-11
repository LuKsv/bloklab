namespace BlokLab.Engine.Laplace;

/// <summary>The oscillating factor of an entry of the inverse transform table.</summary>
public enum TimeShape
{
    /// <summary>No oscillation: <c>t^n e^(pt)</c>.</summary>
    Plain,

    /// <summary><c>e^(pt) sin ωt</c>.</summary>
    Sine,

    /// <summary><c>e^(pt) cos ωt</c>.</summary>
    Cosine,
}
