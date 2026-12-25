// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The oscillating factor of an entry of the inverse transform table.</summary>
// Kształt wyrazu.
public enum TimeShape
{
    /// <summary>No oscillation: <c>t^n e^(pt)</c>.</summary>
    // Bez fali.
    Plain,

    /// <summary><c>e^(pt) sin ωt</c>.</summary>
    // Sinus.
    Sine,

    /// <summary><c>e^(pt) cos ωt</c>.</summary>
    // Cosinus.
    Cosine,
}
