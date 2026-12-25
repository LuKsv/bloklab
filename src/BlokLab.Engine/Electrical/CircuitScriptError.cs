// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A mistake in the text of a circuit: the line (from 1; 0 for the whole circuit) and a Polish message with a hint.</summary>
/// <param name="Line">The number of the line, from 1; 0 when the mistake is in the circuit as a whole.</param>
/// <param name="Message">What is wrong and how to fix it.</param>
// Błąd zapisu obwodu: numer linii i komunikat.
public sealed record CircuitScriptError(int Line, string Message);
