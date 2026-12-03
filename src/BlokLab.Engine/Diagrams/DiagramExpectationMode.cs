namespace BlokLab.Engine.Diagrams;

/// <summary>Whether an expected transfer is compared symbolically or after substituting values.</summary>
public enum DiagramExpectationMode
{
    /// <summary>Keep block names symbolic during comparison.</summary>
    Symbolic,

    /// <summary>Substitute block and parameter values before comparison.</summary>
    Numeric,
}
