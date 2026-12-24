// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Mutable editor session over immutable diagram snapshots.</summary>
// Stan edytora: schemat, zaznaczenie, narzędzie, historia cofania i wersje (logika bez interfejsu, konstruktor główny z napisami).
public sealed class EditorState(EditorTexts texts)
{
    // Napisy edytora (null to błąd).
    private readonly EditorTexts _texts = texts ?? throw new ArgumentNullException(nameof(texts));

    // Najwięcej wpisów w historii cofania.
    private const int HistoryLimit = 200;
    // Historia cofania.
    private readonly List<HistoryEntry> _undo = [];
    // Historia ponawiania.
    private readonly List<HistoryEntry> _redo = [];
    // Zaznaczone elementy (zbiór niezmienny, porównanie po bajtach).
    private ImmutableHashSet<string> _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
    // Zaznaczony przewód.
    private string? _selectedWireId;
    // Miejsce kliknięcia na zaznaczonym przewodzie.
    private GridPoint? _selectedWirePosition;
    // Skopiowany fragment schematu.
    private Diagram? _copiedFragment;
    // Skopiowany fragment jako tekst.
    private string? _copiedScript;
    // Ostatnio wklejony tekst.
    private string? _pasteScript;
    // Ile razy wklejono (do przesunięcia kolejnych kopii).
    private int _pasteCount;
    // Schemat w chwili zapisu (do wykrywania zmian).
    private Diagram _cleanDiagram = Diagram.Empty;
    // Wersje schematu (kroki rozwiązania studenta); na początku jedna.
    private readonly List<VersionSlot> _slots = [new(Document.TaskName, Diagram.Empty)];
    // Numer aktywnej wersji.
    private int _activeVersion;
    // Liczba wersji w chwili zapisu.
    private int _cleanVersionCount = 1;

    // Klasa wewnętrzna: jedna wersja z własnym schematem i historią.
    private sealed class VersionSlot(string name, Diagram diagram)
    {
        // Nazwa wersji.
        public string Name { get; set; } = name;

        // Schemat wersji.
        public Diagram Diagram { get; set; } = diagram;

        // Historia cofania wersji.
        public List<HistoryEntry> Undo { get; set; } = [];

        // Historia ponawiania wersji.
        public List<HistoryEntry> Redo { get; set; } = [];
    }

    /// <summary>Raised after the diagram, selection, tool, or history changes.</summary>
    // Zdarzenie: stan się zmienił (okno odświeża widok; wzorzec obserwatora).
    public event EventHandler? Changed;

    /// <summary>The diagram currently being edited.</summary>
    // Bieżący schemat (zmiana tylko przez metody edytora).
    public Diagram Diagram { get; private set; } = Diagram.Empty;

    /// <summary>Ids of currently selected diagram elements.</summary>
    // Zaznaczone elementy.
    public ImmutableHashSet<string> Selection => _selection;

    /// <summary>Identifier of the selected wire, or null when no wire is selected.</summary>
    // Zaznaczony przewód.
    public string? SelectedWireId => _selectedWireId;

    /// <summary>Grid point where the selected wire was clicked.</summary>
    // Miejsce na zaznaczonym przewodzie.
    public GridPoint? SelectedWirePosition => _selectedWirePosition;

    /// <summary>The currently active interaction mode.</summary>
    // Wybrane narzędzie.
    public EditorTool Tool { get; private set; } = EditorTool.Select;

    /// <summary>Whether an earlier edit can be restored.</summary>
    // Czy można cofnąć.
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Whether an undone edit can be restored again.</summary>
    // Czy można ponowić.
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Whether the diagram differs from the last opened one (or from the empty start), so opening another would lose work.</summary>
    // Czy są niezapisane zmiany.
    public bool IsModified => (!ReferenceEquals(Diagram, _cleanDiagram) && !Diagram.Elements.IsEmpty) || _slots.Count != _cleanVersionCount;

    /// <summary>Remembers that the document as it is now is kept in a file, so <see cref="IsModified"/> is false until the next change.</summary>
    // Oznacza bieżący stan jako zapisany.
    public void MarkSaved()
    {
        // Zapisujemy aktywną wersję.
        SaveActiveVersion();
        // Zapamiętujemy schemat.
        _cleanDiagram = Diagram;
        // Zapamiętujemy liczbę wersji.
        _cleanVersionCount = _slots.Count;
    }

    /// <summary>Remembers that the document is not kept anywhere (e.g. restored from the autosave), so <see cref="IsModified"/> is true.</summary>
    // Oznacza stan jako zmieniony (np. po wczytaniu przykładu).
    public void MarkModified()
    {
        // Pusty schemat odniesienia.
        _cleanDiagram = Diagram.Empty;
        // Niemożliwa liczba wersji.
        _cleanVersionCount = -1;
    }

    /// <summary>Opens <paramref name="diagram"/> in place of the current one; the change can be undone.</summary>
    /// <param name="diagram">Diagram to open.</param>
    /// <param name="description">Short description for the undo history.</param>
    // Wczytuje schemat (z historią, żeby dało się cofnąć).
    public void Load(Diagram diagram, string description)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Opis nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        // Kończymy rysowanie przewodu.
        ConnectionStart = null;
        // Narzędzie zaznaczania.
        Tool = EditorTool.Select;
        // Czyścimy zaznaczenie.
        _selection = _selection.Clear();
        // Bez przewodu.
        _selectedWireId = null;
        // Bez miejsca na przewodzie.
        _selectedWirePosition = null;
        // Ten sam schemat…
        if (ReferenceEquals(diagram, Diagram))
        {
            // …tylko oznaczamy jako zapisany…
            _cleanDiagram = diagram;
            // …powiadamiamy…
            Changed?.Invoke(this, EventArgs.Empty);
            // …i koniec.
            return;
        }

        // Zmieniamy schemat z historią.
        Apply(_ => diagram, description);
        // Nie łączymy z następną zmianą.
        BreakMerge();
        // Wczytany schemat jest zapisany.
        _cleanDiagram = diagram;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Names of the document versions in tab order ("Zadanie", "Krok 1", …).</summary>
    // Nazwy wersji.
    public ImmutableArray<string> VersionNames => [.. _slots.Select(slot => slot.Name)];

    /// <summary>Index of the version being edited.</summary>
    // Numer aktywnej wersji.
    public int ActiveVersion => _activeVersion;

    /// <summary>
    /// Adds a version that starts as a copy of the current diagram and makes it active ("Mój krok"). Each version
    /// has its own undo history.
    /// </summary>
    /// <param name="name">Name of the version; "Krok N" when null.</param>
    // Dodaje nową wersję (kopia bieżącego schematu).
    public void AddVersion(string? name = null)
    {
        // Zapisujemy aktywną.
        SaveActiveVersion();
        // Nowa wersja z nazwą (podaną albo następną).
        VersionSlot slot = new(name ?? ToDocument().NextStepName(), Diagram);
        // Dodajemy.
        _slots.Add(slot);
        // Przełączamy na nią.
        ActivateVersion(_slots.Count - 1);
    }

    /// <summary>Switches to another version; its diagram and its undo history come back as they were.</summary>
    /// <returns>False when the index is not a version or is already active.</returns>
    // Przełącza na wersję.
    public bool SelectVersion(int index)
    {
        // Zły numer albo ta sama…
        if (index < 0 || index >= _slots.Count || index == _activeVersion)
        {
            // …nic nie robimy.
            return false;
        }

        // Zapisujemy aktywną.
        SaveActiveVersion();
        // Przełączamy.
        ActivateVersion(index);
        // Sukces.
        return true;
    }

    /// <summary>The whole document: every version and the active one.</summary>
    // Dokument ze wszystkimi wersjami (do zapisu pliku).
    public Document ToDocument()
    {
        // Zapisujemy aktywną.
        SaveActiveVersion();
        // Dokument z wersji.
        return new Document(_slots.Select(slot => new DocumentVersion(slot.Name, slot.Diagram)), _activeVersion);
    }

    /// <summary>Opens a whole document in place of the current one; the history starts empty.</summary>
    // Wczytuje dokument z wersjami.
    public void LoadDocument(Document document)
    {
        // Dokument nie może być null.
        ArgumentNullException.ThrowIfNull(document);
        // Usuwamy stare wersje.
        _slots.Clear();
        // Dodajemy wersje z dokumentu.
        _slots.AddRange(document.Versions.Select(version => new VersionSlot(version.Name, version.Diagram)));
        // Brak aktywnej (wymusza przełączenie).
        _activeVersion = -1;
        // Przełączamy na aktywną z dokumentu.
        ActivateVersion(document.ActiveIndex);
        // Stan zapisany.
        _cleanDiagram = Diagram;
        // Liczba wersji zapisana.
        _cleanVersionCount = _slots.Count;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Zapisuje bieżący stan w aktywnej wersji.
    private void SaveActiveVersion()
    {
        // Aktywna wersja.
        VersionSlot slot = _slots[_activeVersion];
        // Schemat.
        slot.Diagram = Diagram;
        // Kopia historii cofania.
        slot.Undo = [.. _undo];
        // Kopia historii ponawiania.
        slot.Redo = [.. _redo];
    }

    // Przełącza na wersję.
    private void ActivateVersion(int index)
    {
        // Wersja.
        VersionSlot slot = _slots[index];
        // Numer.
        _activeVersion = index;
        // Jej schemat.
        Diagram = slot.Diagram;
        // Historia cofania…
        _undo.Clear();
        // …z wersji.
        _undo.AddRange(slot.Undo);
        // Historia ponawiania…
        _redo.Clear();
        // …z wersji.
        _redo.AddRange(slot.Redo);
        // Kończymy rysowanie przewodu.
        ConnectionStart = null;
        // Narzędzie zaznaczania.
        Tool = EditorTool.Select;
        // Czyścimy zaznaczenie.
        _selection = _selection.Clear();
        // Bez przewodu.
        _selectedWireId = null;
        // Bez miejsca na przewodzie.
        _selectedWirePosition = null;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Elements and wires currently highlighted on the canvas (not part of the diagram or its history).</summary>
    // Wyróżnienia na schemacie.
    public ImmutableArray<DiagramHighlight> Highlights { get; private set; } = [];

    /// <summary>Replaces the canvas highlights; an empty list clears them.</summary>
    // Ustawia wyróżnienia.
    public void SetHighlights(ImmutableArray<DiagramHighlight> highlights)
    {
        // Brak tablicy…
        if (highlights.IsDefault)
        {
            // …to pusta.
            highlights = [];
        }

        // Te same…
        if (Highlights.SequenceEqual(highlights))
        {
            // …nic nie robimy.
            return;
        }

        // Zapamiętujemy.
        Highlights = highlights;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Highlights the elements of a solution reference (path or loop) with the wires between them; empty ids clear the highlight.</summary>
    // Wyróżnia jedną ścieżkę albo pętlę.
    public void HighlightReference(IReadOnlyList<string> elementIds)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(elementIds);
        // Pusta lista: brak wyróżnień.
        SetHighlights(elementIds.Count == 0 ? [] : [DiagramHighlight.ForReference(Diagram, elementIds)]);
    }

    /// <summary>Highlights several references at once (for example every loop of a non-touching set).</summary>
    // Wyróżnia kilka ścieżek albo pętli.
    public void HighlightReferences(IEnumerable<IReadOnlyList<string>> references)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(references);
        // Wyróżnienie dla każdej niepustej listy.
        SetHighlights([.. references.Where(ids => ids.Count > 0).Select(ids => DiagramHighlight.ForReference(Diagram, ids))]);
    }

    /// <summary>The highlight style of an element, or null when it is not highlighted (the first matching highlight wins).</summary>
    // Styl wyróżnienia elementu albo null.
    public HighlightStyle? HighlightOfElement(string elementId) =>
        Highlights.FirstOrDefault(highlight => highlight.ElementIds.Contains(elementId))?.Style;

    /// <summary>The highlight style of a wire, or null when it is not highlighted.</summary>
    // Styl wyróżnienia przewodu albo null.
    public HighlightStyle? HighlightOfWire(string wireId) =>
        Highlights.FirstOrDefault(highlight => highlight.WireIds.Contains(wireId))?.Style;

    /// <summary>Counts requests to fit the canvas view to the diagram; the canvas fits whenever the number changes.</summary>
    // Licznik próśb o dopasowanie widoku (okno reaguje na zmianę).
    public int FitViewRequests { get; private set; }

    /// <summary>Rearranges the whole diagram with the automatic layout as one undoable edit and fits the view to it.</summary>
    /// <returns>True when the layout changed anything.</returns>
    // Porządkuje schemat układem automatycznym.
    public bool Arrange()
    {
        // Schemat przed.
        Diagram before = Diagram;
        // Układ automatyczny z historią.
        Apply(diagram => diagram.Elements.IsEmpty ? diagram : AutoLayout.Arrange(diagram), _texts.EditorHistoryArrange);
        // Nie łączymy z następną zmianą.
        BreakMerge();
        // Prośba o dopasowanie widoku.
        FitViewRequests++;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Czy coś się zmieniło.
        return !ReferenceEquals(before, Diagram);
    }

    /// <summary>Description of the operation currently available to undo, or null when none is available.</summary>
    // Opis zmiany do cofnięcia.
    public string? UndoDescription => _undo.Count == 0 ? null : _undo[^1].Description;

    /// <summary>Description of the operation currently available to redo, or null when none is available.</summary>
    // Opis zmiany do ponowienia.
    public string? RedoDescription => _redo.Count == 0 ? null : _redo[^1].Description;

    /// <summary>The port from which the current wire connection is being dragged.</summary>
    // Port, z którego rysujemy przewód.
    public PortRef? ConnectionStart { get; private set; }

    /// <summary>Applies an immutable diagram change and records it for undo.</summary>
    /// <param name="change">Function that returns the changed diagram.</param>
    /// <param name="description">Short description of the edit.</param>
    /// <param name="mergeKey">Optional key that groups consecutive changes from one gesture into a single history entry.</param>
    // Zmienia schemat z zapisem w historii; ten sam mergeKey łączy kolejne zmiany w jeden wpis.
    public void Apply(Func<Diagram, Diagram> change, string description, string? mergeKey = null)
    {
        // Zmiana nie może być null.
        ArgumentNullException.ThrowIfNull(change);
        // Opis nie może być pusty.
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        // Klucz łączenia podany…
        if (mergeKey is not null)
        {
            // …nie może być pusty.
            ArgumentException.ThrowIfNullOrWhiteSpace(mergeKey);
        }

        // Nowy schemat (null to błąd).
        Diagram changedDiagram = change(Diagram) ?? throw new InvalidOperationException("Zmiana nie zwróciła schematu.");
        // Nic się nie zmieniło…
        if (ReferenceEquals(changedDiagram, Diagram))
        {
            // …koniec.
            return;
        }

        // Ten sam klucz co ostatni wpis…
        if (mergeKey is not null && _undo.Count > 0 && _undo[^1].MergeKey == mergeKey)
        {
            // …ostatni wpis…
            HistoryEntry previous = _undo[^1];
            // …dostaje nowy stan po zmianie.
            _undo[^1] = previous with { After = changedDiagram };
        }
        // Nowy wpis…
        else
        {
            // …stan przed, po, opis i klucz…
            _undo.Add(new(Diagram, changedDiagram, description, mergeKey));
            // …za dużo wpisów…
            if (_undo.Count > HistoryLimit)
            {
                // …usuwamy najstarszy.
                _undo.RemoveAt(0);
            }
        }

        // Nowy schemat.
        Diagram = changedDiagram;
        // Ponawianie traci sens.
        _redo.Clear();
        // Zaznaczenie tylko istniejących elementów.
        _selection = _selection.Intersect(changedDiagram.Elements.Select(element => element.Id));
        // Zaznaczony przewód zniknął…
        if (_selectedWireId is string wireId && !changedDiagram.Wires.Any(wire => wire.Id == wireId))
        {
            // …bez przewodu…
            _selectedWireId = null;
            // …bez miejsca.
            _selectedWirePosition = null;
        }

        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces the current selection with existing element ids.</summary>
    // Ustawia zaznaczenie elementów.
    public void SetSelection(IEnumerable<string> elementIds, bool preserveWireSelection = false)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(elementIds);
        // Tylko istniejące elementy.
        ImmutableHashSet<string> selection = elementIds
            .Where(id => Diagram.Elements.Any(element => element.Id == id))
            .ToImmutableHashSet(StringComparer.Ordinal);
        // Czy zaznaczenie przewodu znika.
        bool wireChanged = !preserveWireSelection && _selectedWireId is not null;
        // Znika…
        if (wireChanged)
        {
            // …bez przewodu…
            _selectedWireId = null;
            // …bez miejsca.
            _selectedWirePosition = null;
        }

        // Bez zmian…
        if (_selection.SetEquals(selection) && !wireChanged)
        {
            // …koniec.
            return;
        }

        // Zapamiętujemy.
        _selection = selection;
        // Nie łączymy zmian.
        BreakMerge();
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects one diagram element, or toggles it when the additive modifier is active.</summary>
    /// <param name="elementId">Id of an existing element.</param>
    /// <param name="additive">Whether to add or remove the element from the current selection.</param>
    // Zaznacza element (z Ctrl: dodaje albo odejmuje).
    public void SelectElement(string elementId, bool additive = false)
    {
        // Id nie może być null.
        ArgumentNullException.ThrowIfNull(elementId);
        // Brak elementu…
        if (!Diagram.Elements.Any(element => element.Id == elementId))
        {
            // …nic nie robimy.
            return;
        }

        // Nowe zaznaczenie.
        IEnumerable<string> selection = additive
            ? (_selection.Contains(elementId) ? _selection.Remove(elementId) : _selection.Add(elementId))
            : [elementId];
        // Ustawiamy.
        SetSelection(selection, preserveWireSelection: additive);
    }

    /// <summary>Selects an existing wire, optionally preserving a previously selected element for Shift+click.</summary>
    // Zaznacza przewód.
    public void SelectWire(string wireId, GridPoint position, bool additive = false)
    {
        // Id nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(wireId);
        // Brak przewodu…
        if (!Diagram.Wires.Any(wire => wire.Id == wireId))
        {
            // …nic nie robimy.
            return;
        }

        // Czy zaznaczenie elementów znika.
        bool selectionChanged = !additive && !_selection.IsEmpty;
        // Bez Ctrl…
        if (!additive)
        {
            // …czyścimy zaznaczenie elementów.
            _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
        }

        // Bez zmian…
        if (_selectedWireId == wireId && _selectedWirePosition == position && !selectionChanged)
        {
            // …koniec.
            return;
        }

        // Zapamiętujemy przewód.
        _selectedWireId = wireId;
        // Zapamiętujemy miejsce.
        _selectedWirePosition = position;
        // Nie łączymy zmian.
        BreakMerge();
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects every element whose bounds intersect a grid-space rectangle.</summary>
    /// <param name="rectangle">Selection rectangle in grid coordinates.</param>
    // Zaznacza elementy w prostokącie.
    public void SelectInRectangle(GridRectangle rectangle)
    {
        // Elementy w prostokącie.
        IEnumerable<string> elementIds = Diagram.Elements
            .Where(element => Intersects(new ElementGeometry(element).Bounds, rectangle))
            .Select(element => element.Id);
        // Ustawiamy.
        SetSelection(elementIds);
    }

    /// <summary>Moves every selected element by one grid delta and merges consecutive pointer updates into one edit.</summary>
    /// <param name="delta">Snapped movement in grid units.</param>
    /// <param name="mergeKey">Stable key for updates in one pointer gesture.</param>
    // Przesuwa zaznaczone elementy.
    public void MoveSelectionBy(GridPoint delta, string? mergeKey = null)
    {
        // Klucz łączenia podany…
        if (mergeKey is not null)
        {
            // …nie może być pusty.
            ArgumentException.ThrowIfNullOrWhiteSpace(mergeKey);
        }

        // Nic nie zaznaczono albo brak przesunięcia…
        if (_selection.IsEmpty || delta == default)
        {
            // …koniec.
            return;
        }

        // Przesuwamy z historią.
        Apply(diagram =>
        {
            foreach (Element element in diagram.Elements.Where(item => _selection.Contains(item.Id)).ToArray())
            {
                GridPoint position = new(checked(element.Position.X + delta.X), checked(element.Position.Y + delta.Y));
                diagram = diagram.MoveElement(element.Id, position);
            }

            return diagram;
        }, string.Format(_texts.EditorHistoryMoveDescription, string.Join(", ", Diagram.Elements
            .Where(element => _selection.Contains(element.Id))
            .Select(element => element.Name))), mergeKey);
    }

    /// <summary>Selects the next element in canvas reading order, wrapping at either end.</summary>
    /// <param name="reverse">Whether to move backwards, as with Shift+Tab.</param>
    // Zaznacza następny element (klawisz Tab).
    public void SelectNextElement(bool reverse = false)
    {
        // Elementy w kolejności.
        Element[] elements = Diagram.Elements
            .OrderBy(element => element.Position.Y)
            .ThenBy(element => element.Position.X)
            .ThenBy(element => element.Name, StringComparer.Ordinal)
            .ToArray();
        // Brak elementów…
        if (elements.Length == 0)
        {
            // …koniec.
            return;
        }

        // Numer bieżącego.
        int current = reverse
            ? Array.FindLastIndex(elements, element => _selection.Contains(element.Id))
            : Array.FindIndex(elements, element => _selection.Contains(element.Id));
        // Numer następnego (z zawinięciem).
        int next = current < 0
            ? (reverse ? elements.Length - 1 : 0)
            : (current + (reverse ? elements.Length - 1 : 1)) % elements.Length;
        // Zaznaczamy.
        SelectElement(elements[next].Id);
    }

    /// <summary>Deletes the selected elements with their wires, and the selected wire, as one undoable edit.</summary>
    // Usuwa zaznaczone elementy i przewód.
    public void DeleteSelection()
    {
        // Nic nie zaznaczono…
        if (_selection.IsEmpty && _selectedWireId is null)
        {
            // …koniec.
            return;
        }

        // Id zaznaczonych.
        string[] selectedIds = Diagram.Elements
            .Where(element => _selection.Contains(element.Id))
            .Select(element => element.Id)
            .ToArray();
        // Zaczynamy od bieżącego schematu.
        Diagram changed = Diagram;
        // Zaznaczony przewód istnieje…
        if (_selectedWireId is string wireId && changed.Wires.Any(wire => wire.Id == wireId))
        {
            // …odłączamy go.
            changed = changed.Disconnect(wireId);
        }

        // Dla każdego zaznaczonego…
        foreach (string elementId in selectedIds)
        {
            // …gdy jeszcze jest…
            if (changed.Elements.Any(element => element.Id == elementId))
            {
                // …usuwamy go.
                changed = changed.RemoveElement(elementId);
            }
        }

        // Usuwamy zbędne rozgałęzienia.
        changed = RemoveUnneededBranches(changed);
        // Zmiana z historią.
        Apply(_ => changed, selectedIds.Length == 0 ? _texts.EditorHistoryDeleteWireDescription : _texts.EditorHistoryDeleteDescription);
    }

    /// <summary>Starts a wire connection from an output port or an unconnected input port.</summary>
    /// <param name="port">The port where pointer dragging begins.</param>
    /// <param name="error">A Polish explanation when the port cannot start a connection.</param>
    /// <returns>True when the connection can start.</returns>
    // Zaczyna rysowanie przewodu od portu.
    public bool BeginConnection(PortRef port, out string? error)
    {
        // Element portu.
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == port.ElementId);
        // Brak elementu albo portu…
        if (element is null || !element.Ports().Any(candidate => candidate.Reference == port))
        {
            // …błąd…
            error = _texts.EditorConnectMissingPort;
            // …i fałsz.
            return false;
        }

        // Wejście już zajęte…
        if (port.Direction == PortDirection.Input && Diagram.IncomingWire(port) is not null)
        {
            // …błąd…
            error = _texts.EditorConnectInputOccupied;
            // …i fałsz.
            return false;
        }

        // Zapamiętujemy port.
        ConnectionStart = port;
        // Brak błędu.
        error = null;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <summary>Checks whether a dragged connection can end at <paramref name="target"/>.</summary>
    /// <param name="target">Candidate target port.</param>
    /// <param name="error">A Polish explanation when the target is invalid.</param>
    /// <returns>True when the target can be connected.</returns>
    // Czy przewód można zakończyć na tym porcie.
    public bool CanCompleteConnection(PortRef target, out string? error)
    {
        // Brak rysowanego przewodu…
        if (ConnectionStart is not PortRef start)
        {
            // …błąd…
            error = _texts.EditorConnectNoActiveConnection;
            // …i fałsz.
            return false;
        }

        // Zawsze od wyjścia do wejścia.
        (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
        // Próbujemy połączyć…
        try
        {
            // …na kopii schematu…
            _ = Diagram.Connect(from, to);
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat.
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Connects the active wire drag to a compatible target port.</summary>
    /// <param name="target">Candidate target port.</param>
    /// <param name="error">A Polish explanation when the target is invalid.</param>
    /// <returns>True when the connection was added.</returns>
    // Kończy przewód na porcie.
    public bool CompleteConnection(PortRef target, out string? error)
    {
        // Nie da się…
        if (!CanCompleteConnection(target, out error) || ConnectionStart is not PortRef start)
        {
            // …fałsz.
            return false;
        }

        // Zawsze od wyjścia do wejścia.
        (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
        // Element źródłowy.
        Element source = Diagram.Elements.Single(element => element.Id == from.ElementId);
        // Element docelowy.
        Element destination = Diagram.Elements.Single(element => element.Id == to.ElementId);
        // Koniec rysowania.
        ConnectionStart = null;
        // Łączymy z historią („połączono A z B”).
        Apply(diagram => diagram.Connect(from, to), string.Format(_texts.EditorHistoryConnectDescription, source.Name, destination.Name));
        // Sukces.
        return true;
    }

    /// <summary>Inserts a block, sum, or output at the end of a wire drag and connects it in one undoable edit.</summary>
    /// <param name="tool">Element type chosen from the quick menu.</param>
    /// <param name="position">Snapped position on the diagram grid.</param>
    /// <param name="error">A Polish explanation when the selected element cannot be connected.</param>
    /// <returns>True when the element and wire were added.</returns>
    // Wstawia nowy element na końcu rysowanego przewodu (szybkie menu).
    public bool InsertConnectedElement(EditorTool tool, GridPoint position, out string? error)
    {
        // Brak rysowanego przewodu…
        if (ConnectionStart is not PortRef start)
        {
            // …błąd…
            error = _texts.EditorConnectNoActiveConnection;
            // …i fałsz.
            return false;
        }

        // Złe narzędzie albo przewód od wejścia…
        if (tool is not (EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput)
            || (start.Direction == PortDirection.Input && tool == EditorTool.AddOutput))
        {
            // …odpowiedni błąd…
            error = start.Direction == PortDirection.Input ? _texts.EditorQuickMenuOutputUnavailable : _texts.EditorConnectDropHint;
            // …i fałsz.
            return false;
        }

        // Nowy element według narzędzia.
        Element element = tool switch
        {
            // Blok.
            EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(Diagram), position, null, Orientation.Right),
            // Sumator z dwoma wejściami.
            EditorTool.AddSum => new SumElement("", Naming.NextSumName(Diagram), position, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
            // Wyjście.
            EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(Diagram), position),
            // Inne to błąd.
            _ => throw new InvalidOperationException(_texts.EditorConnectDropHint),
        };
        // Dodajemy element.
        Diagram changed = Diagram.AddElement(element);
        // Dodany element (ostatni).
        Element added = changed.Elements[^1];
        // Kierunek połączenia.
        (PortRef from, PortRef to) = start.Direction == PortDirection.Output
            ? (start, PortRef.In(added.Id))
            : (PortRef.Out(added.Id), start);
        // Próbujemy połączyć…
        try
        {
            // …nowy element z portem.
            changed = changed.Connect(from, to);
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }

        // Koniec rysowania.
        ConnectionStart = null;
        // Zmiana z historią.
        Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, added.Name));
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    /// <summary>Checks whether a new wire from a branch point can end at an existing input port.</summary>
    // Czy od punktu na przewodzie można poprowadzić odgałęzienie do portu.
    public bool CanConnectFromWireBranch(string wireId, GridPoint branchPosition, PortRef target)
    {
        // Próbujemy…
        try
        {
            // …rozciąć przewód rozgałęzieniem…
            (Diagram splitDiagram, BranchElement branch) = SplitWire(wireId, branchPosition);
            // …i połączyć.
            _ = splitDiagram.Connect(PortRef.Out(branch.Id), target);
            // Da się.
            return true;
        }
        // Nie da się…
        catch (DiagramException)
        {
            // …fałsz.
            return false;
        }
    }

    /// <summary>Splits a wire at a branch point and connects its new output to an existing input as one edit.</summary>
    // Robi odgałęzienie z punktu na przewodzie do portu.
    public bool ConnectFromWireBranch(string wireId, GridPoint branchPosition, PortRef target, out string? error)
    {
        // Próbujemy…
        try
        {
            // …rozcinamy przewód…
            (Diagram changed, BranchElement branch) = SplitWire(wireId, branchPosition);
            // …łączymy rozgałęzienie z portem…
            changed = changed.Connect(PortRef.Out(branch.Id), target);
            // …zmiana z historią…
            Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, branch.Name));
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Splits a wire and connects a newly inserted block, sum, or output to the new branch.</summary>
    // Wstawia nowy element połączony z punktem na przewodzie.
    public bool InsertElementOnWireBranch(string wireId, GridPoint branchPosition, EditorTool tool, GridPoint elementPosition, out string? error)
    {
        // Złe narzędzie…
        if (tool is not (EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput))
        {
            // …błąd…
            error = _texts.EditorConnectDropHint;
            // …i fałsz.
            return false;
        }

        // Próbujemy…
        try
        {
            // …rozcinamy przewód…
            (Diagram changed, BranchElement branch) = SplitWire(wireId, branchPosition);
            // …nowy element według narzędzia…
            Element element = tool switch
            {
                // Blok.
                EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(changed), elementPosition, null, Orientation.Right),
                // Sumator.
                EditorTool.AddSum => new SumElement("", Naming.NextSumName(changed), elementPosition, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
                // Wyjście.
                EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(changed), elementPosition),
                // Inne to błąd.
                _ => throw new InvalidOperationException(_texts.EditorConnectDropHint),
            };
            // Dodajemy element.
            changed = changed.AddElement(element);
            // Dodany element.
            Element added = changed.Elements[^1];
            // Łączymy rozgałęzienie z jego wejściem.
            changed = changed.Connect(PortRef.Out(branch.Id), PortRef.In(added.Id));
            // Zmiana z historią.
            Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, added.Name));
            // Brak błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Toggles the sign of one summing-junction input as an undoable edit.</summary>
    // Zmienia znak wejścia sumatora (+ na − i odwrotnie).
    public bool ToggleSumInputSign(string elementId, int inputIndex)
    {
        // To nie sumator albo zły numer wejścia…
        if (Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum
            || inputIndex < 0 || inputIndex >= sum.Inputs.Length)
        {
            // …fałsz.
            return false;
        }

        // Wejście.
        SumInput input = sum.Inputs[inputIndex];
        // Sumator ze zmienionym znakiem.
        SumElement changed = sum with { Inputs = sum.Inputs.SetItem(inputIndex, input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus }) };
        // Zmiana z historią.
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        // Sukces.
        return true;
    }

    /// <summary>Changes one summing-junction input side as an undoable edit.</summary>
    // Przenosi wejście sumatora na inną stronę.
    public bool SetSumInputSide(string elementId, int inputIndex, Side side)
    {
        // Zła strona, element albo numer…
        if (!Enum.IsDefined(side)
            || Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum
            || inputIndex < 0 || inputIndex >= sum.Inputs.Length)
        {
            // …fałsz.
            return false;
        }

        // Sumator z wejściem po nowej stronie.
        SumElement changed = sum with { Inputs = sum.Inputs.SetItem(inputIndex, sum.Inputs[inputIndex] with { Side = side }) };
        // Zmiana z historią.
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        // Sukces.
        return true;
    }

    /// <summary>Changes a summing junction's input count, requesting confirmation before disconnecting removed inputs.</summary>
    /// <param name="elementId">The summing junction to update.</param>
    /// <param name="count">The requested number of inputs, from two to four.</param>
    /// <param name="confirmDisconnect">Whether the user confirmed removal of connected inputs.</param>
    /// <param name="requiresConfirmation">True when connected inputs would be removed and need confirmation.</param>
    /// <returns>True when the change was applied.</returns>
    // Zmienia liczbę wejść sumatora (2–4); usunięcie podłączonych wejść wymaga potwierdzenia.
    public bool SetSumInputCount(string elementId, int count, bool confirmDisconnect, out bool requiresConfirmation)
    {
        // Na razie bez potwierdzenia.
        requiresConfirmation = false;
        // Zła liczba albo to nie sumator…
        if (count is < 2 or > 4 || Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum)
        {
            // …fałsz.
            return false;
        }

        // Przewody do wejść, które znikną.
        Wire[] removedWires = Diagram.Wires.Where(wire => wire.To.ElementId == elementId
            && wire.To.Direction == PortDirection.Input && wire.To.Index >= count).ToArray();
        // Są takie, a brak zgody…
        if (removedWires.Length > 0 && !confirmDisconnect)
        {
            // …trzeba zapytać…
            requiresConfirmation = true;
            // …fałsz.
            return false;
        }

        // Bieżące wejścia.
        ImmutableArray<SumInput> inputs = sum.Inputs;
        // Za mało…
        while (inputs.Length < count)
        {
            // …domyślne strony kolejnych wejść…
            Side[] defaultSides = [Side.Left, Side.Bottom, Side.Top, Side.Right];
            // …dodajemy wejście „+”.
            inputs = inputs.Add(new SumInput(Sign.Plus, defaultSides[inputs.Length]));
        }

        // Za dużo: obcinamy.
        inputs = inputs.Take(count).ToImmutableArray();
        // Sumator z nowymi wejściami.
        SumElement changed = sum with { Inputs = inputs };
        // Zaczynamy od bieżącego schematu.
        Diagram changedDiagram = Diagram;
        // Dla każdego przewodu do usuwanego wejścia…
        foreach (Wire wire in removedWires)
        {
            // …odłączamy.
            changedDiagram = changedDiagram.Disconnect(wire.Id);
        }

        // Podmieniamy sumator.
        changedDiagram = changedDiagram.ReplaceElement(changed);
        // Zmiana z historią.
        Apply(_ => changedDiagram, string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        // Sukces.
        return true;
    }

    /// <summary>Flips selected blocks and summing junctions as one undoable edit.</summary>
    /// <returns>True when at least one selected element was flipped.</returns>
    // Odbija zaznaczone bloki i sumatory (kierunek w drugą stronę).
    public bool FlipSelectedElements()
    {
        // Zaznaczone bloki i sumatory.
        Element[] selected = Diagram.Elements.Where(element => _selection.Contains(element.Id)
            && (element is BlockElement or SumElement)).ToArray();
        // Brak…
        if (selected.Length == 0)
        {
            // …fałsz.
            return false;
        }

        // Zaczynamy od bieżącego schematu.
        Diagram changed = Diagram;
        // Dla każdego…
        foreach (Element element in selected)
        {
            // …odbity element…
            Element flipped = element switch
            {
                // Blok.
                BlockElement block => block with { Orientation = block.Orientation.Flip() },
                // Sumator.
                SumElement sum => sum with { Orientation = sum.Orientation.Flip() },
                // Inne bez zmian.
                _ => element,
            };
            // …podmieniamy.
            changed = changed.ReplaceElement(flipped);
        }

        // Zmiana z historią.
        Apply(_ => changed, string.Format(_texts.EditorHistoryFlipDescription, string.Join(", ", selected.Select(element => element.Name))));
        // Sukces.
        return true;
    }

    /// <summary>Sets the size of the selected blocks as one undoable edit.</summary>
    /// <param name="size">The new size.</param>
    /// <returns>True when at least one selected block changed its size.</returns>
    // Zmienia rozmiar zaznaczonych bloków.
    public bool SetSelectedBlockSize(BlockSize size)
    {
        // Zaznaczone bloki o innym rozmiarze.
        BlockElement[] blocks = [.. Diagram.Elements.OfType<BlockElement>().Where(block => _selection.Contains(block.Id) && block.Size != size)];
        // Brak…
        if (blocks.Length == 0)
        {
            // …fałsz.
            return false;
        }

        // Zaczynamy od bieżącego schematu.
        Diagram changed = Diagram;
        // Dla każdego bloku…
        foreach (BlockElement block in blocks)
        {
            // …nowy rozmiar.
            changed = changed.ReplaceElement(block with { Size = size });
        }

        // Zmiana z historią.
        Apply(_ => changed, string.Format(_texts.EditorHistoryResizeDescription, string.Join(", ", blocks.Select(block => block.Name))));
        // Sukces.
        return true;
    }

    /// <summary>Renames an element and records the change for undo.</summary>
    // Zmienia nazwę elementu.
    public bool RenameElement(string elementId, string name, out string? error)
    {
        // Element.
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId);
        // Brak…
        if (element is null)
        {
            // …błąd…
            error = _texts.EditorElementMissing;
            // …i fałsz.
            return false;
        }

        // Ta sama nazwa…
        if (element.Name == name)
        {
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }

        // Próbujemy…
        try
        {
            // …zmienić nazwę…
            Diagram changed = Diagram.Rename(elementId, name);
            // …z historią…
            Apply(_ => changed, string.Format(_texts.EditorHistoryRenameDescription, element.Name));
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }
        // Zła nazwa…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>
    /// Commits the edit box of a block („name = value”, as typed after a double click) as one undoable change; an invalid
    /// draft or a name that is taken leaves the diagram unchanged and returns the Polish message.
    /// </summary>
    /// <param name="blockId">Identifier of the edited block.</param>
    /// <param name="draft">The parsed edit text (<see cref="BlockEditDraft.Parse"/>).</param>
    /// <param name="error">The Polish message when nothing was changed, or null.</param>
    /// <returns>Whether the block now has the drafted name and value.</returns>
    // Zatwierdza edycję bloku (nazwa i wartość).
    public bool CommitBlockEdit(string blockId, BlockEditDraft draft, out string? error)
    {
        // Wpis nie może być null.
        ArgumentNullException.ThrowIfNull(draft);
        // To nie blok…
        if (Diagram.Elements.FirstOrDefault(candidate => candidate.Id == blockId) is not BlockElement block)
        {
            // …błąd…
            error = _texts.EditorElementMissing;
            // …i fałsz.
            return false;
        }

        // Wpis z błędem…
        if (!draft.IsValid)
        {
            // …komunikat podglądu…
            error = draft.Preview.Error;
            // …i fałsz.
            return false;
        }

        // Bez zmian…
        if (block.Name == draft.Name && block.Value == draft.Value)
        {
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }

        // Próbujemy…
        try
        {
            // …blok z nową nazwą i wartością…
            BlockElement updated = block with { Name = draft.Name, Value = draft.Value };
            // …z historią…
            Apply(diagram => diagram.ReplaceElement(updated), string.Format(_texts.EditorHistoryEditBlockDescription, block.Name));
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Sets or clears the transfer value of a block, validating it like the edit box does.</summary>
    /// <param name="elementId">Identifier of the block.</param>
    /// <param name="value">The new value, or null/blank for a symbolic block.</param>
    /// <param name="error">The Polish validation message, or null.</param>
    /// <returns>Whether the value is now as requested.</returns>
    // Ustawia wartość bloku.
    public bool SetBlockValue(string elementId, string? value, out string? error)
    {
        // To nie blok…
        if (Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId) is not BlockElement block)
        {
            // …błąd…
            error = _texts.EditorElementMissing;
            // …i fałsz.
            return false;
        }

        // Wartość bez spacji albo brak.
        string? normalizedValue = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        // Sprawdzamy wpis „nazwa = wartość”.
        BlockEditDraft draft = BlockEditDraft.Parse(Diagram, elementId,
            normalizedValue is null ? block.Name : $"{block.Name} = {normalizedValue}", _texts.ExpressionDivideByZero);
        // Błąd…
        if (!draft.IsValid)
        {
            // …komunikat…
            error = draft.Preview.Error;
            // …i fałsz.
            return false;
        }

        // Bez zmian…
        if (block.Value == draft.Value)
        {
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }

        // Blok z nową wartością.
        BlockElement changed = block with { Value = draft.Value };
        // Zmiana z historią.
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryValueDescription, block.Name));
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    /// <summary>Changes a block or sum orientation and records the change for undo.</summary>
    // Ustawia kierunek elementu.
    public bool SetElementOrientation(string elementId, Orientation orientation, out string? error)
    {
        // Zły kierunek…
        if (!Enum.IsDefined(orientation))
        {
            // …błąd…
            error = _texts.EditorElementOrientationInvalid;
            // …i fałsz.
            return false;
        }

        // Element.
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId);
        // Element z nowym kierunkiem (tylko blok i sumator).
        Element? changed = element switch
        {
            // Blok.
            BlockElement block => block with { Orientation = orientation },
            // Sumator.
            SumElement sum => sum with { Orientation = orientation },
            // Inne nie mają kierunku.
            _ => null,
        };
        // Brak elementu albo kierunku…
        if (element is null || changed is null)
        {
            // …odpowiedni błąd…
            error = element is null ? _texts.EditorElementMissing : _texts.EditorElementOrientationInvalid;
            // …i fałsz.
            return false;
        }

        // Bez zmian…
        if (element == changed)
        {
            // …brak błędu…
            error = null;
            // …sukces.
            return true;
        }

        // Zmiana z historią.
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryOrientationDescription, element.Name));
        // Brak błędu.
        error = null;
        // Sukces.
        return true;
    }

    /// <summary>Inserts an input at the cursor or appends a connected quick-chain element after the selection.</summary>
    /// <param name="tool">Input, block, sum, or output to insert.</param>
    /// <param name="cursorPosition">Grid position used when no chain source is selected.</param>
    /// <param name="error">A Polish explanation when the selected source cannot be extended.</param>
    /// <returns>True when the element was added.</returns>
    // Szybki łańcuch: dodaje element za zaznaczonym i od razu łączy.
    public bool AddQuickChainElement(EditorTool tool, GridPoint cursorPosition, out string? error)
    {
        // Złe narzędzie…
        if (tool is not (EditorTool.AddInput or EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput))
        {
            // …błąd…
            error = _texts.EditorQuickChainConnectionError;
            // …i fałsz.
            return false;
        }

        // Jedyny zaznaczony element albo null.
        Element? selected = _selection.Count == 1
            ? Diagram.Elements.FirstOrDefault(element => _selection.Contains(element.Id))
            : null;
        // Czy łączyć (zaznaczony ma wyjście, a nowy nie jest wejściem).
        bool connect = tool != EditorTool.AddInput && selected?.Ports().Any(port => port.Reference.Direction == PortDirection.Output) == true;
        // Kierunek jak u zaznaczonego.
        Orientation orientation = selected switch
        {
            // Blok.
            BlockElement block => block.Orientation,
            // Sumator.
            SumElement sum => sum.Orientation,
            // Domyślnie w prawo.
            _ => Orientation.Right,
        };
        // Miejsce: za zaznaczonym albo przy kursorze.
        GridPoint position = connect && selected is not null
            ? new GridPoint(checked(selected.Position.X + 8), selected.Position.Y)
            : cursorPosition;
        // Nowy element według narzędzia.
        Element element = tool switch
        {
            // Wejście.
            EditorTool.AddInput => new InputElement("", Naming.NextInputName(Diagram), position),
            // Blok.
            EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(Diagram, orientation), position, null, orientation),
            // Sumator.
            EditorTool.AddSum => new SumElement("", Naming.NextSumName(Diagram), position,
                [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], orientation),
            // Wyjście.
            EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(Diagram), position),
            // Inne to błąd.
            _ => throw new InvalidOperationException(_texts.EditorQuickChainConnectionError),
        };

        // Próbujemy…
        try
        {
            // …dodajemy element…
            Diagram changed = Diagram.AddElement(element);
            // …dodany element…
            Element added = changed.Elements[^1];
            // …trzeba połączyć…
            if (connect && selected is not null)
            {
                // …łączymy z zaznaczonym.
                changed = changed.Connect(PortRef.Out(selected.Id), PortRef.In(added.Id));
            }

            // Zmiana z historią.
            Apply(_ => changed, string.Format(_texts.EditorHistoryQuickChainDescription, added.Name));
            // Zaznaczamy nowy element.
            SetSelection([added.Id]);
            // Brak błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Creates a negative feedback branch from a selected wire or pickoff node to a summing junction.</summary>
    // Szybkie sprzężenie zwrotne: z przewodu albo rozgałęzienia do sumatora.
    public bool CreateQuickFeedbackLoop(string? wireId, GridPoint? branchPosition, string? branchElementId, string sumElementId, out string? error)
    {
        // Trzeba podać dokładnie jedno: przewód albo rozgałęzienie…
        if ((wireId is null) == (branchElementId is null)
            || Diagram.Elements.FirstOrDefault(element => element.Id == sumElementId) is not SumElement sum)
        {
            // …błąd…
            error = _texts.EditorQuickFeedbackSelectionError;
            // …i fałsz.
            return false;
        }

        // Przewód bez miejsca…
        if (wireId is not null && branchPosition is null)
        {
            // …błąd…
            error = _texts.EditorQuickFeedbackSelectionError;
            // …i fałsz.
            return false;
        }

        // Zaczynamy od bieżącego schematu.
        Diagram changed = Diagram;
        // Rozgałęzienie, z którego wychodzi sprzężenie.
        BranchElement branch;
        // Próbujemy…
        try
        {
            // …podano przewód…
            if (wireId is not null)
            {
                // …rozcinamy go rozgałęzieniem…
                (changed, branch) = SplitWire(wireId, branchPosition!.Value);
            }
            // …podano istniejące rozgałęzienie…
            else if (Diagram.Elements.FirstOrDefault(element => element.Id == branchElementId) is BranchElement selectedBranch)
            {
                // …używamy go…
                branch = selectedBranch;
            }
            // …inaczej…
            else
            {
                // …błąd…
                error = _texts.EditorQuickFeedbackSelectionError;
                // …i fałsz.
                return false;
            }

            // Pierwsze wolne wejście sumatora (albo −1).
            int inputIndex = Enumerable.Range(0, sum.Inputs.Length).FirstOrDefault(index =>
                sum.Inputs[index].Side == Side.Bottom && changed.IncomingWire(PortRef.In(sum.Id, index)) is null, -1);
            // Wejścia sumatora.
            ImmutableArray<SumInput> inputs = sum.Inputs;
            // Brak wolnego…
            if (inputIndex < 0)
            {
                // …a już cztery…
                if (inputs.Length >= 4)
                {
                    // …błąd…
                    error = _texts.EditorQuickFeedbackSumFull;
                    // …i fałsz.
                    return false;
                }

                // Nowe wejście na końcu…
                inputIndex = inputs.Length;
                // …z minusem od dołu.
                inputs = inputs.Add(new SumInput(Sign.Minus, Side.Bottom));
            }
            // Jest wolne…
            else
            {
                // …zmieniamy je na minus od dołu.
                inputs = inputs.SetItem(inputIndex, new SumInput(Sign.Minus, Side.Bottom));
            }

            // Sumator z nowymi wejściami.
            SumElement changedSum = sum with { Inputs = inputs };
            // Podmieniamy.
            changed = changed.ReplaceElement(changedSum);
            // Blok sprzężenia skierowany w lewo.
            BlockElement feedback = new("", Naming.NextBlockName(changed, Orientation.Left),
                new GridPoint(checked(sum.Position.X + 1), checked(sum.Position.Y + 4)), null, Orientation.Left);
            // Dodajemy go.
            changed = changed.AddElement(feedback);
            // Dodany blok.
            feedback = (BlockElement)changed.Elements[^1];
            // Rozgałęzienie → blok sprzężenia.
            changed = changed.Connect(PortRef.Out(branch.Id), PortRef.In(feedback.Id));
            // Blok sprzężenia → wejście sumatora.
            changed = changed.Connect(PortRef.Out(feedback.Id), PortRef.In(sum.Id, inputIndex));
            // Zmiana z historią.
            Apply(_ => changed, string.Format(_texts.EditorHistoryQuickFeedbackDescription, feedback.Name, sum.Name));
            // Zaznaczamy blok sprzężenia.
            SetSelection([feedback.Id]);
            // Brak błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Nie da się…
        catch (DiagramException exception)
        {
            // …komunikat…
            error = exception.Message;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Copies the selected elements and their internal connections as BlokScript.</summary>
    // Kopiuje zaznaczenie; zwraca tekst BlokScript do schowka.
    public string? CopySelection()
    {
        // Nic nie zaznaczono…
        if (_selection.IsEmpty)
        {
            // …brak tekstu.
            return null;
        }

        // Pusty fragment.
        Diagram fragment = Diagram.Empty;
        // Dodajemy zaznaczone elementy…
        foreach (Element element in Diagram.Elements.Where(element => _selection.Contains(element.Id)))
        {
            // …po kolei.
            fragment = fragment.AddElement(element);
        }

        // Przewody między zaznaczonymi…
        foreach (Wire wire in Diagram.Wires.Where(wire => _selection.Contains(wire.From.ElementId) && _selection.Contains(wire.To.ElementId)))
        {
            // …też kopiujemy.
            fragment = fragment.Connect(wire.From, wire.To);
        }

        // Wartości parametrów (w stałej kolejności)…
        foreach ((string name, string expression) in Diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            // …też kopiujemy.
            fragment = fragment.WithValue(name, expression);
        }

        // Zapamiętujemy fragment.
        _copiedFragment = fragment;
        // Fragment uzupełniony wejściami i wyjściami jako tekst.
        string script = BlokScriptPrinter.Print(CreateClipboardDiagram(fragment, _selection));
        // Inny tekst niż poprzednio…
        if (!string.Equals(script, _copiedScript, StringComparison.Ordinal))
        {
            // …liczymy wklejenia od nowa…
            _pasteCount = 0;
            // …i zapamiętujemy tekst.
            _pasteScript = script;
        }

        // Zapamiętujemy skopiowany tekst.
        _copiedScript = script;
        // Zwracamy go.
        return _copiedScript;
    }

    /// <summary>Pastes BlokScript or the last internally copied fragment with fresh names and an offset.</summary>
    // Wkleja tekst ze schowka (albo ostatnio skopiowany).
    public bool PasteSelection(string? script, out string? error)
    {
        // Pusty tekst…
        if (string.IsNullOrWhiteSpace(script))
        {
            // …używamy skopiowanego.
            script = _copiedScript;
        }

        // Nadal pusty…
        if (string.IsNullOrWhiteSpace(script))
        {
            // …błąd…
            error = _texts.EditorClipboardEmpty;
            // …i fałsz.
            return false;
        }

        // Próbujemy…
        try
        {
            // …inny tekst niż poprzednio wklejony…
            if (!string.Equals(script, _pasteScript, StringComparison.Ordinal))
            {
                // …liczymy od nowa…
                _pasteCount = 0;
                // …zapamiętujemy.
                _pasteScript = script;
            }

            // Fragment: zapamiętany albo odczytany z tekstu.
            Diagram fragment = script == _copiedScript && _copiedFragment is not null
                ? _copiedFragment
                : BlokScriptParser.Parse(script);
            // Zaczynamy od bieżącego schematu.
            Diagram changed = Diagram;
            // Dla każdego parametru fragmentu…
            foreach ((string name, string expression) in fragment.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                // …inna wartość tej samej nazwy…
                if (changed.Values.TryGetValue(name, out string? existing) && existing != expression)
                {
                    // …konflikt…
                    error = string.Format(_texts.EditorClipboardParameterConflict, name);
                    // …i fałsz.
                    return false;
                }

                // Nowy parametr…
                if (existing is null)
                {
                    // …dodajemy.
                    changed = changed.WithValue(name, expression);
                }
            }

            // Przesunięcie kolejnych kopii.
            int offset = checked((_pasteCount + 1) * 2);
            // Stare id → nowe id.
            Dictionary<string, string> ids = new(StringComparer.Ordinal);
            // Id wklejonych elementów.
            List<string> pastedIds = [];
            // Dla każdego elementu fragmentu…
            foreach (Element element in fragment.Elements)
            {
                // …nowa wolna nazwa według typu…
                string name = element switch
                {
                    // Wejście.
                    InputElement => Naming.NextInputName(changed),
                    // Wyjście.
                    OutputElement => Naming.NextOutputName(changed),
                    // Sumator.
                    SumElement => Naming.NextSumName(changed),
                    // Rozgałęzienie.
                    BranchElement => Naming.NextBranchName(changed),
                    // Blok.
                    BlockElement block => Naming.NextBlockName(changed, block.Orientation),
                    // Inne to błąd.
                    _ => throw new DiagramException(_texts.EditorClipboardInvalid),
                };
                // …kopia elementu…
                Element pasted = element with
                {
                    // …nowe id nada schemat…
                    Id = string.Empty,
                    // …nowa nazwa…
                    Name = name,
                    // …przesunięte położenie (checked: błąd przy przepełnieniu).
                    Position = new GridPoint(checked(element.Position.X + offset), checked(element.Position.Y + offset)),
                };
                // Dodajemy.
                changed = changed.AddElement(pasted);
                // Dodany element.
                Element added = changed.Elements[^1];
                // Zapamiętujemy nowe id.
                ids.Add(element.Id, added.Id);
                // Do zaznaczenia.
                pastedIds.Add(added.Id);
            }

            // Dla każdego przewodu fragmentu…
            foreach (Wire wire in fragment.Wires)
            {
                // …łączymy nowe elementy.
                changed = changed.Connect(
                    new PortRef(ids[wire.From.ElementId], PortDirection.Output, wire.From.Index),
                    new PortRef(ids[wire.To.ElementId], PortDirection.Input, wire.To.Index));
            }

            // Zmiana z historią.
            Apply(_ => changed, _texts.EditorHistoryPasteDescription);
            // Zaznaczamy wklejone.
            SetSelection(pastedIds);
            // Kolejne wklejenie dalej.
            _pasteCount++;
            // Brak błędu.
            error = null;
            // Sukces.
            return true;
        }
        // Zły tekst, błąd schematu albo przepełnienie…
        catch (Exception exception) when (exception is FormatException or DiagramException or OverflowException)
        {
            // …komunikat…
            error = exception is FormatException ? exception.Message : _texts.EditorClipboardInvalid;
            // …i fałsz.
            return false;
        }
    }

    /// <summary>Duplicates the selected fragment through the same serialization path as copy and paste.</summary>
    // Powiela zaznaczenie (kopiuj + wklej).
    public bool DuplicateSelection(out string? error)
    {
        // Kopiujemy.
        string? script = CopySelection();
        // Wklejamy.
        return PasteSelection(script, out error);
    }

    // Uzupełnia fragment wejściami i wyjściami, żeby był poprawnym schematem.
    private Diagram CreateClipboardDiagram(Diagram fragment, ImmutableHashSet<string> selectedIds)
    {
        // Zaczynamy od fragmentu.
        Diagram clipboard = fragment;
        // Dla każdego przewodu schematu…
        foreach (Wire wire in Diagram.Wires)
        {
            // …czy źródło jest zaznaczone…
            bool sourceSelected = selectedIds.Contains(wire.From.ElementId);
            // …czy cel jest zaznaczony…
            bool destinationSelected = selectedIds.Contains(wire.To.ElementId);
            // …oba albo żaden…
            if (sourceSelected == destinationSelected)
            {
                // …pomijamy.
                continue;
            }

            // Zaznaczony tylko cel…
            if (destinationSelected)
            {
                // …element docelowy…
                Element destination = clipboard.Elements.Single(element => element.Id == wire.To.ElementId);
                // …nowe wejście przed nim…
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(destination.Position.X - 3), destination.Position.Y));
                // …dodajemy…
                clipboard = clipboard.AddElement(input);
                // …i łączymy.
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), wire.To);
            }
            // Zaznaczone tylko źródło…
            else
            {
                // …element źródłowy…
                Element source = clipboard.Elements.Single(element => element.Id == wire.From.ElementId);
                // …nowe wyjście za nim…
                OutputElement output = new("", Naming.NextOutputName(clipboard), new GridPoint(checked(source.Position.X + 3), source.Position.Y));
                // …dodajemy…
                clipboard = clipboard.AddElement(output);
                // …i łączymy.
                clipboard = clipboard.Connect(wire.From, PortRef.In(clipboard.Elements[^1].Id));
            }
        }

        // Każdy blok bez wejścia…
        foreach (BlockElement block in clipboard.Elements.OfType<BlockElement>())
        {
            // …(bez przewodu)…
            if (clipboard.IncomingWire(PortRef.In(block.Id)) is null)
            {
                // …dostaje nowe wejście…
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(block.Position.X - 3), block.Position.Y));
                // …dodajemy…
                clipboard = clipboard.AddElement(input);
                // …i łączymy.
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), PortRef.In(block.Id));
            }
        }

        // Każdy sumator bez żadnego podłączonego wejścia…
        foreach (SumElement sum in clipboard.Elements.OfType<SumElement>())
        {
            // …(wszystkie wolne)…
            if (sum.Inputs.Length > 0 && !Enumerable.Range(0, sum.Inputs.Length).Any(index => clipboard.IncomingWire(PortRef.In(sum.Id, index)) is not null))
            {
                // …dostaje nowe wejście…
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(sum.Position.X - 3), sum.Position.Y));
                // …dodajemy…
                clipboard = clipboard.AddElement(input);
                // …i łączymy z pierwszym wejściem.
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), PortRef.In(sum.Id, 0));
            }
        }

        // Brak wejścia…
        if (clipboard.Elements.OfType<InputElement>().Any() is false)
        {
            // …dodajemy jedno.
            clipboard = clipboard.AddElement(new InputElement("", Naming.NextInputName(clipboard), default));
        }

        // Brak wyjścia…
        if (clipboard.Elements.OfType<OutputElement>().Any() is false)
        {
            // …źródło: rozgałęzienie albo inny element z wolnym wyjściem.
            Element? source = clipboard.Elements.OfType<BranchElement>().Cast<Element>()
                .Concat(clipboard.Elements.Where(element => element is BlockElement or SumElement or InputElement))
                .FirstOrDefault(element => element is BranchElement || clipboard.OutgoingWires(PortRef.Out(element.Id)).IsEmpty);
            // Brak źródła…
            if (source is null)
            {
                // …bierzemy pierwszy przewód…
                Wire wire = clipboard.Wires[0];
                // …jego cel…
                Element originalTarget = clipboard.Elements.Single(element => element.Id == wire.To.ElementId);
                // …nowe rozgałęzienie przed celem…
                BranchElement branch = new("", Naming.NextBranchName(clipboard), new GridPoint(checked(originalTarget.Position.X - 2), originalTarget.Position.Y));
                // …rozcinamy przewód…
                clipboard = clipboard.Disconnect(wire.Id).AddElement(branch);
                // …id rozgałęzienia…
                string branchId = clipboard.Elements[^1].Id;
                // …łączymy źródło z rozgałęzieniem…
                clipboard = clipboard.Connect(wire.From, PortRef.In(branchId));
                // …i rozgałęzienie z celem…
                clipboard = clipboard.Connect(PortRef.Out(branchId), wire.To);
                // …źródłem jest rozgałęzienie.
                source = clipboard.Elements[^1];
            }

            // Nowe wyjście.
            OutputElement output = new("", Naming.NextOutputName(clipboard), new GridPoint(checked(source.Position.X + 3), source.Position.Y));
            // Dodajemy.
            clipboard = clipboard.AddElement(output);
            // Łączymy ze źródłem.
            clipboard = clipboard.Connect(PortRef.Out(source.Id), PortRef.In(clipboard.Elements[^1].Id));
        }

        // Każde wyjście bez przewodu…
        foreach (OutputElement output in clipboard.Elements.OfType<OutputElement>())
        {
            // …(niepodłączone)…
            if (clipboard.IncomingWire(PortRef.In(output.Id)) is null)
            {
                // …wolne wejście…
                InputElement? freeInput = clipboard.Elements.OfType<InputElement>()
                    .FirstOrDefault(input => clipboard.OutgoingWires(PortRef.Out(input.Id)).IsEmpty);
                // …brak…
                if (freeInput is null)
                {
                    // …nowe wejście…
                    freeInput = new InputElement("", Naming.NextInputName(clipboard), new GridPoint(checked(output.Position.X - 3), output.Position.Y));
                    // …dodajemy…
                    clipboard = clipboard.AddElement(freeInput);
                    // …dodany element.
                    freeInput = (InputElement)clipboard.Elements[^1];
                }

                // Łączymy wejście z wyjściem.
                clipboard = clipboard.Connect(PortRef.Out(freeInput.Id), PortRef.In(output.Id));
            }
        }

        // Gotowy schemat do schowka.
        return clipboard;
    }

    // Rozcina przewód rozgałęzieniem w podanym miejscu.
    private (Diagram Diagram, BranchElement Branch) SplitWire(string wireId, GridPoint position)
    {
        // Przewód (brak to błąd).
        Wire wire = Diagram.Wires.FirstOrDefault(candidate => candidate.Id == wireId)
            ?? throw new DiagramException(_texts.EditorConnectMissingPort);
        // Nowe rozgałęzienie.
        BranchElement branch = new("", Naming.NextBranchName(Diagram), position);
        // Odłączamy przewód i dodajemy rozgałęzienie.
        Diagram changed = Diagram.Disconnect(wire.Id).AddElement(branch);
        // Dodane rozgałęzienie.
        branch = (BranchElement)changed.Elements[^1];
        // Źródło → rozgałęzienie.
        changed = changed.Connect(wire.From, PortRef.In(branch.Id));
        // Rozgałęzienie → cel.
        changed = changed.Connect(PortRef.Out(branch.Id), wire.To);
        // Nowy schemat i rozgałęzienie.
        return (changed, branch);
    }

    /// <summary>Cancels a wire connection that has not been dropped on a valid target.</summary>
    // Przerywa rysowanie przewodu.
    public void CancelConnection()
    {
        // Nic nie rysujemy…
        if (ConnectionStart is null)
        {
            // …koniec.
            return;
        }

        // Koniec rysowania.
        ConnectionStart = null;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Sets the active interaction mode.</summary>
    // Wybiera narzędzie.
    public void SetTool(EditorTool tool)
    {
        // Nieznane narzędzie…
        if (!Enum.IsDefined(tool))
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(tool), "Wybrane narzędzie edytora jest nieobsługiwane.");
        }

        // To samo…
        if (Tool == tool)
        {
            // …koniec.
            return;
        }

        // Zapamiętujemy.
        Tool = tool;
        // Nie łączymy zmian.
        BreakMerge();
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Creates an element of the active placement tool at a snapped grid position.</summary>
    /// <param name="position">Position on the diagram grid.</param>
    /// <returns>The element added to the diagram.</returns>
    // Wstawia element wybranego narzędzia w punkcie.
    public Element PlaceElement(GridPoint position)
    {
        // Nowy element.
        Element element = CreateElement(Diagram, Tool, position, "");

        // Dodajemy z historią.
        Apply(diagram => diagram.AddElement(element), string.Format(_texts.EditorHistoryAddDescription, element.Name));
        // Dodany element.
        return Diagram.Elements[^1];
    }

    /// <summary>
    /// The tidy position for an element of the active placement tool when the mouse is at <paramref name="cursor"/>
    /// (see <see cref="PlacementTidy"/>); the cursor itself when the tool places nothing.
    /// </summary>
    /// <param name="cursor">The grid point under the mouse.</param>
    // Porządne miejsce dla nowego elementu przy kursorze.
    public GridPoint TidyPosition(GridPoint cursor) => CreatePreviewElement(default) is Element prototype
        ? PlacementTidy.Position(Diagram, prototype, cursor)
        : cursor;

    /// <summary>Creates a non-persistent element preview using the next available conventional name.</summary>
    /// <param name="position">Position on the diagram grid.</param>
    /// <returns>The preview element, or null when the current tool does not place elements.</returns>
    // Podgląd elementu pod kursorem (tylko dla narzędzi wstawiania).
    public Element? CreatePreviewElement(GridPoint position) => IsPlacementTool(Tool)
        ? CreateElement(Diagram, Tool, position, "preview")
        : null;

    /// <summary>Restores the diagram before the most recent edit.</summary>
    // Cofa ostatnią zmianę (Ctrl+Z).
    public bool Undo()
    {
        // Brak historii…
        if (_undo.Count == 0)
        {
            // …fałsz.
            return false;
        }

        // Ostatni wpis.
        HistoryEntry entry = _undo[^1];
        // Usuwamy go z cofania…
        _undo.RemoveAt(_undo.Count - 1);
        // …i dodajemy do ponawiania.
        _redo.Add(entry);
        // Schemat sprzed zmiany.
        Diagram = entry.Before;
        // Zaznaczenie tylko istniejących.
        _selection = _selection.Intersect(Diagram.Elements.Select(element => element.Id));
        // Nie łączymy zmian.
        BreakMerge();
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <summary>Reapplies the most recently undone edit.</summary>
    // Ponawia cofniętą zmianę (Ctrl+Y).
    public bool Redo()
    {
        // Brak historii…
        if (_redo.Count == 0)
        {
            // …fałsz.
            return false;
        }

        // Ostatni wpis.
        HistoryEntry entry = _redo[^1];
        // Usuwamy go z ponawiania…
        _redo.RemoveAt(_redo.Count - 1);
        // …i dodajemy do cofania.
        _undo.Add(entry);
        // Schemat po zmianie.
        Diagram = entry.After;
        // Zaznaczenie tylko istniejących.
        _selection = _selection.Intersect(Diagram.Elements.Select(element => element.Id));
        // Nie łączymy zmian.
        BreakMerge();
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    // Kończy łączenie zmian (następna zmiana to nowy wpis).
    private void BreakMerge()
    {
        // Ostatni wpis ma klucz…
        if (_undo.Count > 0 && _undo[^1].MergeKey is not null)
        {
            // …usuwamy go.
            _undo[^1] = _undo[^1] with { MergeKey = null };
        }
    }

    // Czy dwa prostokąty na siebie nachodzą.
    private static bool Intersects(GridRectangle first, GridRectangle second) =>
        first.X <= second.Right && first.Right >= second.X
        && first.Y <= second.Bottom && first.Bottom >= second.Y;

    // Usuwa rozgałęzienia, które nic nie rozgałęziają.
    private static Diagram RemoveUnneededBranches(Diagram diagram)
    {
        // Powtarzamy, dopóki są takie.
        while (true)
        {
            // Rozgałęzienie z najwyżej jednym wyjściem.
            BranchElement? branch = diagram.Elements.OfType<BranchElement>().FirstOrDefault(candidate =>
                diagram.IncomingWire(PortRef.In(candidate.Id)) is null
                || diagram.OutgoingWires(PortRef.Out(candidate.Id)).Length <= 1);
            // Brak…
            if (branch is null)
            {
                // …gotowe.
                return diagram;
            }

            // Przewód wchodzący.
            Wire? incoming = diagram.IncomingWire(PortRef.In(branch.Id));
            // Przewody wychodzące.
            ImmutableArray<Wire> outgoing = diagram.OutgoingWires(PortRef.Out(branch.Id));
            // Bez wejścia albo bez wyjść…
            if (incoming is null || outgoing.Length == 0)
            {
                // …usuwamy samo rozgałęzienie…
                diagram = diagram.RemoveElement(branch.Id);
                // …i dalej.
                continue;
            }

            // Jedyne wyjście.
            Wire remainingOutput = outgoing[0];
            // Usuwamy rozgałęzienie z przewodami…
            diagram = diagram.Disconnect(incoming.Id).Disconnect(remainingOutput.Id).RemoveElement(branch.Id);
            // …i łączymy bezpośrednio.
            diagram = diagram.Connect(incoming.From, remainingOutput.To);
        }
    }

    // Nowy element według narzędzia.
    private static Element CreateElement(Diagram diagram, EditorTool tool, GridPoint position, string id) => tool switch
    {
        // Wejście.
        EditorTool.AddInput => new InputElement(id, Naming.NextInputName(diagram), position),
        // Wyjście.
        EditorTool.AddOutput => new OutputElement(id, Naming.NextOutputName(diagram), position),
        // Blok.
        EditorTool.AddBlock => new BlockElement(id, Naming.NextBlockName(diagram), position, null, Orientation.Right),
        // Sumator z dwoma wejściami.
        EditorTool.AddSum => new SumElement(id, Naming.NextSumName(diagram), position, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
        // Rozgałęzienie.
        EditorTool.AddBranch => new BranchElement(id, Naming.NextBranchName(diagram), position),
        // Inne to błąd.
        _ => throw new InvalidOperationException("Najpierw wybierz narzędzie wstawiania z palety."),
    };

    // Czy narzędzie wstawia element.
    private static bool IsPlacementTool(EditorTool tool) => tool is
        EditorTool.AddInput or EditorTool.AddOutput or EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddBranch;

    // Rekord wewnętrzny: wpis historii (przed, po, opis, klucz łączenia).
    private sealed record HistoryEntry(Diagram Before, Diagram After, string Description, string? MergeKey);
}
