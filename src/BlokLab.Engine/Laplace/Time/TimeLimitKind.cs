// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>How a function of time behaves for t → ∞.</summary>
// Rodzaje granicy.
public enum TimeLimitKind
{
    /// <summary>The limit exists and is finite.</summary>
    // Skończona.
    Finite,

    /// <summary>The function grows without bound (a pole with a positive real part, or a multiple pole on the imaginary axis).</summary>
    // Nieograniczona.
    Unbounded,

    /// <summary>No limit: an undamped oscillation (poles ±jω).</summary>
    // Oscyluje.
    Oscillates,

    /// <summary>It depends on the signs of the parameters.</summary>
    // Zależy od parametrów.
    DependsOnParameters,
}
