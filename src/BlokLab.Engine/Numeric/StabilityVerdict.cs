// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>Result of the pole test (docs/MATH.md §11).</summary>
// Werdykt stabilności.
public enum StabilityVerdict
{
    /// <summary>All poles have Re &lt; 0.</summary>
    // Stabilny: wszystkie bieguny mają Re < 0.
    Stable,

    /// <summary>No pole in the right half-plane, but at least one on the imaginary axis.</summary>
    // Na granicy: bieguny na osi urojonej, żadnego po prawej.
    Marginal,

    /// <summary>At least one pole has Re &gt; 0.</summary>
    // Niestabilny: biegun z Re > 0.
    Unstable,
}
