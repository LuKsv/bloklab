namespace BlokLab.Engine.Diagrams;

/// <summary>Severity of a diagram validation issue.</summary>
public enum IssueSeverity
{
    /// <summary>The diagram cannot be solved until the issue is fixed.</summary>
    Error,

    /// <summary>The diagram can be solved, but may not match the user's intent.</summary>
    Warning,
}
