namespace BlokLab.Engine.Criteria;

/// <summary>What the Routh criterion says about a system.</summary>
public enum RouthStability
{
    /// <summary>All roots have a negative real part.</summary>
    AsymptoticallyStable,

    /// <summary>No root has a positive real part, but there are simple roots on the imaginary axis (including zero).</summary>
    Marginal,

    /// <summary>A root has a positive real part, or a multiple root lies on the imaginary axis.</summary>
    Unstable,
}
