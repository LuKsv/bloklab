// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Whether a port takes a signal in or gives it out.</summary>
// Wyliczenie: kierunek portu.
public enum PortDirection
{
    /// <summary>An input port: exactly one wire ends here.</summary>
    // Wejście.
    Input,

    /// <summary>An output port: wires start here.</summary>
    // Wyjście.
    Output,
}
