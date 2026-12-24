// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// The text view of the diagram (docs/UX.md §4, F13): the BlokScript of the diagram, kept in step with it in both directions.
/// What the user types is applied to the drawing by <see cref="Apply"/> (the window waits for a quiet moment first); any other
/// change of the diagram rewrites the text, unless the user is in the middle of typing. A text with errors leaves the drawing
/// as it is and lists the errors; a text that gives the same diagram changes nothing, so one undo undoes one edit.
/// </summary>
// Stan pola z tekstem schematu; IDisposable, bo nasłuchuje zdarzeń edytora.
public sealed class ScriptViewState : IDisposable
{
    // Edytor.
    private readonly EditorState _editor;
    // Opis zmiany w historii.
    private readonly string _historyDescription;
    // Schemat ostatnio zastosowany z tekstu.
    private Diagram? _fromText;
    // Bieżący tekst.
    private string _text;
    // Czy użytkownik właśnie pisze.
    private bool _userEditing;

    /// <summary>A view of <paramref name="editor"/>; <paramref name="historyDescription"/> names the change in the undo history.</summary>
    // Konstruktor.
    public ScriptViewState(EditorState editor, string historyDescription)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Opis nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(historyDescription);
        // Zapamiętujemy opis.
        _historyDescription = historyDescription;
        // Tekst z bieżącego schematu.
        _text = ScriptSync.ToText(editor.Diagram);
        // Nasłuchujemy zmian edytora.
        _editor.Changed += OnEditorChanged;
    }

    /// <summary>Raised when the text or the list of errors changes.</summary>
    // Zdarzenie: tekst albo błędy się zmieniły.
    public event EventHandler? Changed;

    /// <summary>The text shown: the user's own wording after typing, otherwise the BlokScript of the diagram.</summary>
    // Bieżący tekst.
    public string Text => _text;

    /// <summary>The errors of the text, in Polish with the place; empty when the text is fine.</summary>
    // Błędy ostatniego zastosowania.
    public ImmutableArray<BlokScriptDiagnostic> Errors { get; private set; } = [];

    /// <summary>Whether the user has typed and the text has not been applied yet.</summary>
    // Czy użytkownik pisze.
    public bool IsEditing => _userEditing;

    /// <summary>The user typed: <paramref name="text"/> is now the text; it reaches the drawing with <see cref="Apply"/>.</summary>
    // Użytkownik zmienia tekst.
    public void SetText(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Zapamiętujemy.
        _text = text;
        // Użytkownik pisze.
        _userEditing = true;
    }

    /// <summary>Puts the text on the drawing as one undoable change; with errors the drawing stays and <see cref="Errors"/> is filled.</summary>
    /// <returns>True when the text was valid (whether or not the drawing had to change).</returns>
    // Stosuje tekst do schematu.
    public bool Apply()
    {
        // Koniec pisania.
        _userEditing = false;
        // Czytamy tekst.
        ScriptSyncResult result = ScriptSync.FromText(_editor.Diagram, _text);
        // Błędy.
        Errors = result.Errors;
        // Brak schematu…
        if (result.Diagram is not Diagram diagram)
        {
            // …powiadamiamy…
            Changed?.Invoke(this, EventArgs.Empty);
            // …i fałsz.
            return false;
        }

        // Nothing to do when the text describes the drawing as it already is.
        if (ScriptSync.ToText(diagram) != ScriptSync.ToText(_editor.Diagram) || !SamePlaces(diagram, _editor.Diagram))
        {
            // Zapamiętujemy, że schemat pochodzi z tekstu.
            _fromText = diagram;
            // Zmieniamy schemat w edytorze (z historią).
            _editor.Apply(_ => diagram, _historyDescription);
        }

        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <inheritdoc/>
    // Przestajemy nasłuchiwać.
    public void Dispose() => _editor.Changed -= OnEditorChanged;

    // Reakcja na zmianę schematu w edytorze.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // A change that came from this text keeps the user's own wording.
        if (ReferenceEquals(_editor.Diagram, _fromText) || _userEditing)
        {
            // …nic nie robimy.
            return;
        }

        // Nowy tekst ze schematu.
        string text = ScriptSync.ToText(_editor.Diagram);
        // Tekst się zmienił…
        if (text != _text)
        {
            // …zapamiętujemy…
            _text = text;
            // …błędy już nieaktualne…
            Errors = [];
            // …powiadamiamy.
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Czy dwa schematy mają te same elementy w tych samych miejscach.
    private static bool SamePlaces(Diagram first, Diagram second) =>
        first.Elements.Length == second.Elements.Length
        && first.Elements.All(element => second.FindByName(element.Name) is Element other && other.Position == element.Position);
}
