namespace BlokLab.Engine.Numeric;

/// <summary>Result of the pole test (docs/MATH.md §11).</summary>
public enum StabilityVerdict
{
    /// <summary>All poles have Re &lt; 0.</summary>
    Stable,

    /// <summary>No pole in the right half-plane, but at least one on the imaginary axis.</summary>
    Marginal,

    /// <summary>At least one pole has Re &gt; 0.</summary>
    Unstable,
}
