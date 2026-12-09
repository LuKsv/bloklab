namespace BlokLab.Cli;

/// <summary>Method used by <c>bloklab solve</c> to compute and describe the transfer.</summary>
public enum SolveMethod
{
    /// <summary>Mason's gain formula.</summary>
    Mason,

    /// <summary>Signal equations solved by substitution.</summary>
    Equations,

    /// <summary>Signal equations solved with Cramer's rule.</summary>
    Cramer,

    /// <summary>Step-by-step reduction of the diagram (transformation rules).</summary>
    Reduction,
}
