// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>A mistake in the notation of a mechanical system: the line (0 for the whole system) and a Polish message.</summary>
// Błąd zapisu: numer linii i komunikat po polsku.
public sealed record MechanicalScriptError(int Line, string Message);
