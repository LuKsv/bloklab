namespace BlokLab.Engine.Diagrams;

/// <summary>A port reference together with the side of its element where it is located.</summary>
/// <param name="Reference">Stable reference to the port.</param>
/// <param name="Side">The side where the port is drawn.</param>
public readonly record struct ElementPort(PortRef Reference, Side Side);
