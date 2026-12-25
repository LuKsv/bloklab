// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>What the Routh criterion says about a system.</summary>
// Werdykt stabilności z Routha.
public enum RouthStability
{
    /// <summary>All roots have a negative real part.</summary>
    // Stabilny asymptotycznie.
    AsymptoticallyStable,

    /// <summary>No root has a positive real part, but there are simple roots on the imaginary axis (including zero).</summary>
    // Na granicy stabilności.
    Marginal,

    /// <summary>A root has a positive real part, or a multiple root lies on the imaginary axis.</summary>
    // Niestabilny.
    Unstable,
}
