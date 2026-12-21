namespace BlokLab.Engine.Laplace.Time;

/// <summary>How a function of time behaves for t → ∞.</summary>
public enum TimeLimitKind
{
    /// <summary>The limit exists and is finite.</summary>
    Finite,

    /// <summary>The function grows without bound (a pole with a positive real part, or a multiple pole on the imaginary axis).</summary>
    Unbounded,

    /// <summary>No limit: an undamped oscillation (poles ±jω).</summary>
    Oscillates,

    /// <summary>It depends on the signs of the parameters.</summary>
    DependsOnParameters,
}
