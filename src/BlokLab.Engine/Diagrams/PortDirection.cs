namespace BlokLab.Engine.Diagrams;

/// <summary>Whether a port takes a signal in or gives it out.</summary>
public enum PortDirection
{
    /// <summary>An input port: exactly one wire ends here.</summary>
    Input,

    /// <summary>An output port: wires start here.</summary>
    Output,
}
