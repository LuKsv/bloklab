using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Web.State;

/// <summary>The diagram read from the text view, or the errors that prevent it.</summary>
/// <param name="Diagram">New diagram when the text is correct.</param>
/// <param name="Errors">Parser and validation errors with line numbers.</param>
public sealed record ScriptSyncResult(Diagram? Diagram, ImmutableArray<BlokScriptDiagnostic> Errors)
{
    /// <summary>Whether the text gave a diagram.</summary>
    public bool IsSuccess => Diagram is not null;
}
