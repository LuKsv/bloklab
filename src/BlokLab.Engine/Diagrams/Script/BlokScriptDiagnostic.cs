// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>A localized BlokScript error with a stable code and one-based source position.</summary>
// Błąd w tekście: kod, linia, kolumna, komunikat.
public sealed record BlokScriptDiagnostic(string Code, int Line, int Column, string Message);
