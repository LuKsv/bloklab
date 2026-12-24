// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>The diagram read from the text view, or the errors that prevent it.</summary>
/// <param name="Diagram">New diagram when the text is correct.</param>
/// <param name="Errors">Parser and validation errors with line numbers.</param>
// Rekord: wynik czytania tekstu (schemat albo błędy).
public sealed record ScriptSyncResult(Diagram? Diagram, ImmutableArray<BlokScriptDiagnostic> Errors)
{
    /// <summary>Whether the text gave a diagram.</summary>
    // Czy się udało.
    public bool IsSuccess => Diagram is not null;
}
