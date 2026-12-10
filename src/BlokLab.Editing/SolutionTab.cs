namespace BlokLab.Editing;

/// <summary>Tabs of the solution panel.</summary>
public enum SolutionTab
{
    /// <summary>Final transfer functions.</summary>
    Result,

    /// <summary>Step-by-step diagram transformations.</summary>
    Steps,

    /// <summary>Mason's gain formula.</summary>
    Mason,

    /// <summary>Signal equations and Cramer's rule.</summary>
    Equations,

    /// <summary>Values of blocks and parameters, the numeric result, poles and zeros, stability and plots.</summary>
    Numeric,
}
