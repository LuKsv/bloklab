using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing;

/// <summary>
/// The text view of the diagram (docs/UX.md §4, F13): the BlokScript of the diagram, kept in step with it in both directions.
/// What the user types is applied to the drawing by <see cref="Apply"/> (the window waits for a quiet moment first); any other
/// change of the diagram rewrites the text, unless the user is in the middle of typing. A text with errors leaves the drawing
/// as it is and lists the errors; a text that gives the same diagram changes nothing, so one undo undoes one edit.
/// </summary>
public sealed class ScriptViewState : IDisposable
{
    private readonly EditorState _editor;
    private readonly string _historyDescription;
    private Diagram? _fromText;
    private string _text;
    private bool _userEditing;

    /// <summary>A view of <paramref name="editor"/>; <paramref name="historyDescription"/> names the change in the undo history.</summary>
    public ScriptViewState(EditorState editor, string historyDescription)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        ArgumentException.ThrowIfNullOrWhiteSpace(historyDescription);
        _historyDescription = historyDescription;
        _text = ScriptSync.ToText(editor.Diagram);
        _editor.Changed += OnEditorChanged;
    }

    /// <summary>Raised when the text or the list of errors changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The text shown: the user's own wording after typing, otherwise the BlokScript of the diagram.</summary>
    public string Text => _text;

    /// <summary>The errors of the text, in Polish with the place; empty when the text is fine.</summary>
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; private set; } = [];

    /// <summary>Whether the user has typed and the text has not been applied yet.</summary>
    public bool IsEditing => _userEditing;

    /// <summary>The user typed: <paramref name="text"/> is now the text; it reaches the drawing with <see cref="Apply"/>.</summary>
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        _userEditing = true;
    }

    /// <summary>Puts the text on the drawing as one undoable change; with errors the drawing stays and <see cref="Errors"/> is filled.</summary>
    /// <returns>True when the text was valid (whether or not the drawing had to change).</returns>
    public bool Apply()
    {
        _userEditing = false;
        ScriptSyncResult result = ScriptSync.FromText(_editor.Diagram, _text);
        Errors = result.Errors;
        if (result.Diagram is not Diagram diagram)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return false;
        }

        // Nothing to do when the text describes the drawing as it already is.
        if (ScriptSync.ToText(diagram) != ScriptSync.ToText(_editor.Diagram) || !SamePlaces(diagram, _editor.Diagram))
        {
            _fromText = diagram;
            _editor.Apply(_ => diagram, _historyDescription);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <inheritdoc/>
    public void Dispose() => _editor.Changed -= OnEditorChanged;

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // A change that came from this text keeps the user's own wording.
        if (ReferenceEquals(_editor.Diagram, _fromText) || _userEditing)
        {
            return;
        }

        string text = ScriptSync.ToText(_editor.Diagram);
        if (text != _text)
        {
            _text = text;
            Errors = [];
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static bool SamePlaces(Diagram first, Diagram second) =>
        first.Elements.Length == second.Elements.Length
        && first.Elements.All(element => second.FindByName(element.Name) is Element other && other.Position == element.Position);
}
