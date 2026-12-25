// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>What happens to the error as time goes on.</summary>
// Rodzaj uchybu ustalonego.
public enum SteadyStateKind
{
    /// <summary>The error settles at a finite value (possibly zero).</summary>
    // Skończony.
    Finite,

    /// <summary>The error grows without limit although the system is stable (the input is too demanding for its type).</summary>
    // Nieskończony.
    Infinite,

    /// <summary>The system is not asymptotically stable, so there is no steady state.</summary>
    // Nie istnieje (układ niestabilny).
    None,
}
