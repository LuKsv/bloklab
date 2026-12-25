// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>An invalid operation on a block diagram, reported in Polish for the user.</summary>
// Wyjątek błędnego schematu; dziedziczy po InvalidOperationException.
public sealed class DiagramException(string message) : InvalidOperationException(message);
