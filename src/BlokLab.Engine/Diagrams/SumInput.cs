namespace BlokLab.Engine.Diagrams;

/// <summary>An input of a summing junction, including its sign and side.</summary>
/// <param name="Sign">Whether the signal is added or subtracted.</param>
/// <param name="Side">Side where the input port is located.</param>
public readonly record struct SumInput(Sign Sign, Side Side);
