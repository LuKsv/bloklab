// Przestrzeń nazw BlokScript.
namespace BlokLab.Engine.Diagrams.Script;

/// <summary>A token and its one-based source location.</summary>
/// <param name="Kind">Lexical category.</param>
/// <param name="Text">Exact source text, except end-of-line and end tokens.</param>
/// <param name="Line">One-based line number.</param>
/// <param name="Column">One-based column number.</param>
/// <param name="CanonicalValue">Normalized keyword spelling, or null for non-keywords.</param>
// Token: rodzaj, tekst, linia, kolumna, wartość ujednolicona.
public sealed record ScriptToken(
    ScriptTokenKind Kind,
    string Text,
    int Line,
    int Column,
    string? CanonicalValue = null);
