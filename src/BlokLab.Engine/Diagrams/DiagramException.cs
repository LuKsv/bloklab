namespace BlokLab.Engine.Diagrams;

/// <summary>An invalid operation on a block diagram, reported in Polish for the user.</summary>
public sealed class DiagramException(string message) : InvalidOperationException(message);
