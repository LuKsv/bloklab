namespace BlokLab.Engine.SteadyState;

/// <summary>What happens to the error as time goes on.</summary>
public enum SteadyStateKind
{
    /// <summary>The error settles at a finite value (possibly zero).</summary>
    Finite,

    /// <summary>The error grows without limit although the system is stable (the input is too demanding for its type).</summary>
    Infinite,

    /// <summary>The system is not asymptotically stable, so there is no steady state.</summary>
    None,
}
