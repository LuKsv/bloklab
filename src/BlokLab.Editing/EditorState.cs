using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing;

/// <summary>Mutable editor session over immutable diagram snapshots.</summary>
public sealed class EditorState(EditorTexts texts)
{
    private readonly EditorTexts _texts = texts ?? throw new ArgumentNullException(nameof(texts));

    private const int HistoryLimit = 200;
    private readonly List<HistoryEntry> _undo = [];
    private readonly List<HistoryEntry> _redo = [];
    private ImmutableHashSet<string> _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
    private string? _selectedWireId;
    private GridPoint? _selectedWirePosition;
    private Diagram? _copiedFragment;
    private string? _copiedScript;
    private string? _pasteScript;
    private int _pasteCount;
    private Diagram _cleanDiagram = Diagram.Empty;
    private readonly List<VersionSlot> _slots = [new(Document.TaskName, Diagram.Empty)];
    private int _activeVersion;
    private int _cleanVersionCount = 1;

    private sealed class VersionSlot(string name, Diagram diagram)
    {
        public string Name { get; set; } = name;

        public Diagram Diagram { get; set; } = diagram;

        public List<HistoryEntry> Undo { get; set; } = [];

        public List<HistoryEntry> Redo { get; set; } = [];
    }

    /// <summary>Raised after the diagram, selection, tool, or history changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The diagram currently being edited.</summary>
    public Diagram Diagram { get; private set; } = Diagram.Empty;

    /// <summary>Ids of currently selected diagram elements.</summary>
    public ImmutableHashSet<string> Selection => _selection;

    /// <summary>Identifier of the selected wire, or null when no wire is selected.</summary>
    public string? SelectedWireId => _selectedWireId;

    /// <summary>Grid point where the selected wire was clicked.</summary>
    public GridPoint? SelectedWirePosition => _selectedWirePosition;

    /// <summary>The currently active interaction mode.</summary>
    public EditorTool Tool { get; private set; } = EditorTool.Select;

    /// <summary>Whether an earlier edit can be restored.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Whether an undone edit can be restored again.</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Whether the diagram differs from the last opened one (or from the empty start), so opening another would lose work.</summary>
    public bool IsModified => (!ReferenceEquals(Diagram, _cleanDiagram) && !Diagram.Elements.IsEmpty) || _slots.Count != _cleanVersionCount;

    /// <summary>Remembers that the document as it is now is kept in a file, so <see cref="IsModified"/> is false until the next change.</summary>
    public void MarkSaved()
    {
        SaveActiveVersion();
        _cleanDiagram = Diagram;
        _cleanVersionCount = _slots.Count;
    }

    /// <summary>Remembers that the document is not kept anywhere (e.g. restored from the autosave), so <see cref="IsModified"/> is true.</summary>
    public void MarkModified()
    {
        _cleanDiagram = Diagram.Empty;
        _cleanVersionCount = -1;
    }

    /// <summary>Opens <paramref name="diagram"/> in place of the current one; the change can be undone.</summary>
    /// <param name="diagram">Diagram to open.</param>
    /// <param name="description">Short description for the undo history.</param>
    public void Load(Diagram diagram, string description)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ConnectionStart = null;
        Tool = EditorTool.Select;
        _selection = _selection.Clear();
        _selectedWireId = null;
        _selectedWirePosition = null;
        if (ReferenceEquals(diagram, Diagram))
        {
            _cleanDiagram = diagram;
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        Apply(_ => diagram, description);
        BreakMerge();
        _cleanDiagram = diagram;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Names of the document versions in tab order ("Zadanie", "Krok 1", …).</summary>
    public ImmutableArray<string> VersionNames => [.. _slots.Select(slot => slot.Name)];

    /// <summary>Index of the version being edited.</summary>
    public int ActiveVersion => _activeVersion;

    /// <summary>
    /// Adds a version that starts as a copy of the current diagram and makes it active ("Mój krok"). Each version
    /// has its own undo history.
    /// </summary>
    /// <param name="name">Name of the version; "Krok N" when null.</param>
    public void AddVersion(string? name = null)
    {
        SaveActiveVersion();
        VersionSlot slot = new(name ?? ToDocument().NextStepName(), Diagram);
        _slots.Add(slot);
        ActivateVersion(_slots.Count - 1);
    }

    /// <summary>Switches to another version; its diagram and its undo history come back as they were.</summary>
    /// <returns>False when the index is not a version or is already active.</returns>
    public bool SelectVersion(int index)
    {
        if (index < 0 || index >= _slots.Count || index == _activeVersion)
        {
            return false;
        }

        SaveActiveVersion();
        ActivateVersion(index);
        return true;
    }

    /// <summary>The whole document: every version and the active one.</summary>
    public Document ToDocument()
    {
        SaveActiveVersion();
        return new Document(_slots.Select(slot => new DocumentVersion(slot.Name, slot.Diagram)), _activeVersion);
    }

    /// <summary>Opens a whole document in place of the current one; the history starts empty.</summary>
    public void LoadDocument(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _slots.Clear();
        _slots.AddRange(document.Versions.Select(version => new VersionSlot(version.Name, version.Diagram)));
        _activeVersion = -1;
        ActivateVersion(document.ActiveIndex);
        _cleanDiagram = Diagram;
        _cleanVersionCount = _slots.Count;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void SaveActiveVersion()
    {
        VersionSlot slot = _slots[_activeVersion];
        slot.Diagram = Diagram;
        slot.Undo = [.. _undo];
        slot.Redo = [.. _redo];
    }

    private void ActivateVersion(int index)
    {
        VersionSlot slot = _slots[index];
        _activeVersion = index;
        Diagram = slot.Diagram;
        _undo.Clear();
        _undo.AddRange(slot.Undo);
        _redo.Clear();
        _redo.AddRange(slot.Redo);
        ConnectionStart = null;
        Tool = EditorTool.Select;
        _selection = _selection.Clear();
        _selectedWireId = null;
        _selectedWirePosition = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Elements and wires currently highlighted on the canvas (not part of the diagram or its history).</summary>
    public ImmutableArray<DiagramHighlight> Highlights { get; private set; } = [];

    /// <summary>Replaces the canvas highlights; an empty list clears them.</summary>
    public void SetHighlights(ImmutableArray<DiagramHighlight> highlights)
    {
        if (highlights.IsDefault)
        {
            highlights = [];
        }

        if (Highlights.SequenceEqual(highlights))
        {
            return;
        }

        Highlights = highlights;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Highlights the elements of a solution reference (path or loop) with the wires between them; empty ids clear the highlight.</summary>
    public void HighlightReference(IReadOnlyList<string> elementIds)
    {
        ArgumentNullException.ThrowIfNull(elementIds);
        SetHighlights(elementIds.Count == 0 ? [] : [DiagramHighlight.ForReference(Diagram, elementIds)]);
    }

    /// <summary>Highlights several references at once (for example every loop of a non-touching set).</summary>
    public void HighlightReferences(IEnumerable<IReadOnlyList<string>> references)
    {
        ArgumentNullException.ThrowIfNull(references);
        SetHighlights([.. references.Where(ids => ids.Count > 0).Select(ids => DiagramHighlight.ForReference(Diagram, ids))]);
    }

    /// <summary>The highlight style of an element, or null when it is not highlighted (the first matching highlight wins).</summary>
    public HighlightStyle? HighlightOfElement(string elementId) =>
        Highlights.FirstOrDefault(highlight => highlight.ElementIds.Contains(elementId))?.Style;

    /// <summary>The highlight style of a wire, or null when it is not highlighted.</summary>
    public HighlightStyle? HighlightOfWire(string wireId) =>
        Highlights.FirstOrDefault(highlight => highlight.WireIds.Contains(wireId))?.Style;

    /// <summary>Counts requests to fit the canvas view to the diagram; the canvas fits whenever the number changes.</summary>
    public int FitViewRequests { get; private set; }

    /// <summary>Rearranges the whole diagram with the automatic layout as one undoable edit and fits the view to it.</summary>
    /// <returns>True when the layout changed anything.</returns>
    public bool Arrange()
    {
        Diagram before = Diagram;
        Apply(diagram => diagram.Elements.IsEmpty ? diagram : AutoLayout.Arrange(diagram), _texts.EditorHistoryArrange);
        BreakMerge();
        FitViewRequests++;
        Changed?.Invoke(this, EventArgs.Empty);
        return !ReferenceEquals(before, Diagram);
    }

    /// <summary>Description of the operation currently available to undo, or null when none is available.</summary>
    public string? UndoDescription => _undo.Count == 0 ? null : _undo[^1].Description;

    /// <summary>Description of the operation currently available to redo, or null when none is available.</summary>
    public string? RedoDescription => _redo.Count == 0 ? null : _redo[^1].Description;

    /// <summary>The port from which the current wire connection is being dragged.</summary>
    public PortRef? ConnectionStart { get; private set; }

    /// <summary>Applies an immutable diagram change and records it for undo.</summary>
    /// <param name="change">Function that returns the changed diagram.</param>
    /// <param name="description">Short description of the edit.</param>
    /// <param name="mergeKey">Optional key that groups consecutive changes from one gesture into a single history entry.</param>
    public void Apply(Func<Diagram, Diagram> change, string description, string? mergeKey = null)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (mergeKey is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mergeKey);
        }

        Diagram changedDiagram = change(Diagram) ?? throw new InvalidOperationException("Zmiana nie zwróciła schematu.");
        if (ReferenceEquals(changedDiagram, Diagram))
        {
            return;
        }

        if (mergeKey is not null && _undo.Count > 0 && _undo[^1].MergeKey == mergeKey)
        {
            HistoryEntry previous = _undo[^1];
            _undo[^1] = previous with { After = changedDiagram };
        }
        else
        {
            _undo.Add(new(Diagram, changedDiagram, description, mergeKey));
            if (_undo.Count > HistoryLimit)
            {
                _undo.RemoveAt(0);
            }
        }

        Diagram = changedDiagram;
        _redo.Clear();
        _selection = _selection.Intersect(changedDiagram.Elements.Select(element => element.Id));
        if (_selectedWireId is string wireId && !changedDiagram.Wires.Any(wire => wire.Id == wireId))
        {
            _selectedWireId = null;
            _selectedWirePosition = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces the current selection with existing element ids.</summary>
    public void SetSelection(IEnumerable<string> elementIds, bool preserveWireSelection = false)
    {
        ArgumentNullException.ThrowIfNull(elementIds);
        ImmutableHashSet<string> selection = elementIds
            .Where(id => Diagram.Elements.Any(element => element.Id == id))
            .ToImmutableHashSet(StringComparer.Ordinal);
        bool wireChanged = !preserveWireSelection && _selectedWireId is not null;
        if (wireChanged)
        {
            _selectedWireId = null;
            _selectedWirePosition = null;
        }

        if (_selection.SetEquals(selection) && !wireChanged)
        {
            return;
        }

        _selection = selection;
        BreakMerge();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects one diagram element, or toggles it when the additive modifier is active.</summary>
    /// <param name="elementId">Id of an existing element.</param>
    /// <param name="additive">Whether to add or remove the element from the current selection.</param>
    public void SelectElement(string elementId, bool additive = false)
    {
        ArgumentNullException.ThrowIfNull(elementId);
        if (!Diagram.Elements.Any(element => element.Id == elementId))
        {
            return;
        }

        IEnumerable<string> selection = additive
            ? (_selection.Contains(elementId) ? _selection.Remove(elementId) : _selection.Add(elementId))
            : [elementId];
        SetSelection(selection, preserveWireSelection: additive);
    }

    /// <summary>Selects an existing wire, optionally preserving a previously selected element for Shift+click.</summary>
    public void SelectWire(string wireId, GridPoint position, bool additive = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wireId);
        if (!Diagram.Wires.Any(wire => wire.Id == wireId))
        {
            return;
        }

        bool selectionChanged = !additive && !_selection.IsEmpty;
        if (!additive)
        {
            _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
        }

        if (_selectedWireId == wireId && _selectedWirePosition == position && !selectionChanged)
        {
            return;
        }

        _selectedWireId = wireId;
        _selectedWirePosition = position;
        BreakMerge();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects every element whose bounds intersect a grid-space rectangle.</summary>
    /// <param name="rectangle">Selection rectangle in grid coordinates.</param>
    public void SelectInRectangle(GridRectangle rectangle)
    {
        IEnumerable<string> elementIds = Diagram.Elements
            .Where(element => Intersects(new ElementGeometry(element).Bounds, rectangle))
            .Select(element => element.Id);
        SetSelection(elementIds);
    }

    /// <summary>Moves every selected element by one grid delta and merges consecutive pointer updates into one edit.</summary>
    /// <param name="delta">Snapped movement in grid units.</param>
    /// <param name="mergeKey">Stable key for updates in one pointer gesture.</param>
    public void MoveSelectionBy(GridPoint delta, string? mergeKey = null)
    {
        if (mergeKey is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mergeKey);
        }

        if (_selection.IsEmpty || delta == default)
        {
            return;
        }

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
    public void SelectNextElement(bool reverse = false)
    {
        Element[] elements = Diagram.Elements
            .OrderBy(element => element.Position.Y)
            .ThenBy(element => element.Position.X)
            .ThenBy(element => element.Name, StringComparer.Ordinal)
            .ToArray();
        if (elements.Length == 0)
        {
            return;
        }

        int current = reverse
            ? Array.FindLastIndex(elements, element => _selection.Contains(element.Id))
            : Array.FindIndex(elements, element => _selection.Contains(element.Id));
        int next = current < 0
            ? (reverse ? elements.Length - 1 : 0)
            : (current + (reverse ? elements.Length - 1 : 1)) % elements.Length;
        SelectElement(elements[next].Id);
    }

    /// <summary>Deletes the selected elements with their wires, and the selected wire, as one undoable edit.</summary>
    public void DeleteSelection()
    {
        if (_selection.IsEmpty && _selectedWireId is null)
        {
            return;
        }

        string[] selectedIds = Diagram.Elements
            .Where(element => _selection.Contains(element.Id))
            .Select(element => element.Id)
            .ToArray();
        Diagram changed = Diagram;
        if (_selectedWireId is string wireId && changed.Wires.Any(wire => wire.Id == wireId))
        {
            changed = changed.Disconnect(wireId);
        }

        foreach (string elementId in selectedIds)
        {
            if (changed.Elements.Any(element => element.Id == elementId))
            {
                changed = changed.RemoveElement(elementId);
            }
        }

        changed = RemoveUnneededBranches(changed);
        Apply(_ => changed, selectedIds.Length == 0 ? _texts.EditorHistoryDeleteWireDescription : _texts.EditorHistoryDeleteDescription);
    }

    /// <summary>Starts a wire connection from an output port or an unconnected input port.</summary>
    /// <param name="port">The port where pointer dragging begins.</param>
    /// <param name="error">A Polish explanation when the port cannot start a connection.</param>
    /// <returns>True when the connection can start.</returns>
    public bool BeginConnection(PortRef port, out string? error)
    {
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == port.ElementId);
        if (element is null || !element.Ports().Any(candidate => candidate.Reference == port))
        {
            error = _texts.EditorConnectMissingPort;
            return false;
        }

        if (port.Direction == PortDirection.Input && Diagram.IncomingWire(port) is not null)
        {
            error = _texts.EditorConnectInputOccupied;
            return false;
        }

        ConnectionStart = port;
        error = null;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Checks whether a dragged connection can end at <paramref name="target"/>.</summary>
    /// <param name="target">Candidate target port.</param>
    /// <param name="error">A Polish explanation when the target is invalid.</param>
    /// <returns>True when the target can be connected.</returns>
    public bool CanCompleteConnection(PortRef target, out string? error)
    {
        if (ConnectionStart is not PortRef start)
        {
            error = _texts.EditorConnectNoActiveConnection;
            return false;
        }

        (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
        try
        {
            _ = Diagram.Connect(from, to);
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Connects the active wire drag to a compatible target port.</summary>
    /// <param name="target">Candidate target port.</param>
    /// <param name="error">A Polish explanation when the target is invalid.</param>
    /// <returns>True when the connection was added.</returns>
    public bool CompleteConnection(PortRef target, out string? error)
    {
        if (!CanCompleteConnection(target, out error) || ConnectionStart is not PortRef start)
        {
            return false;
        }

        (PortRef from, PortRef to) = start.Direction == PortDirection.Output ? (start, target) : (target, start);
        Element source = Diagram.Elements.Single(element => element.Id == from.ElementId);
        Element destination = Diagram.Elements.Single(element => element.Id == to.ElementId);
        ConnectionStart = null;
        Apply(diagram => diagram.Connect(from, to), string.Format(_texts.EditorHistoryConnectDescription, source.Name, destination.Name));
        return true;
    }

    /// <summary>Inserts a block, sum, or output at the end of a wire drag and connects it in one undoable edit.</summary>
    /// <param name="tool">Element type chosen from the quick menu.</param>
    /// <param name="position">Snapped position on the diagram grid.</param>
    /// <param name="error">A Polish explanation when the selected element cannot be connected.</param>
    /// <returns>True when the element and wire were added.</returns>
    public bool InsertConnectedElement(EditorTool tool, GridPoint position, out string? error)
    {
        if (ConnectionStart is not PortRef start)
        {
            error = _texts.EditorConnectNoActiveConnection;
            return false;
        }

        if (tool is not (EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput)
            || (start.Direction == PortDirection.Input && tool == EditorTool.AddOutput))
        {
            error = start.Direction == PortDirection.Input ? _texts.EditorQuickMenuOutputUnavailable : _texts.EditorConnectDropHint;
            return false;
        }

        Element element = tool switch
        {
            EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(Diagram), position, null, Orientation.Right),
            EditorTool.AddSum => new SumElement("", Naming.NextSumName(Diagram), position, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
            EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(Diagram), position),
            _ => throw new InvalidOperationException(_texts.EditorConnectDropHint),
        };
        Diagram changed = Diagram.AddElement(element);
        Element added = changed.Elements[^1];
        (PortRef from, PortRef to) = start.Direction == PortDirection.Output
            ? (start, PortRef.In(added.Id))
            : (PortRef.Out(added.Id), start);
        try
        {
            changed = changed.Connect(from, to);
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }

        ConnectionStart = null;
        Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, added.Name));
        error = null;
        return true;
    }

    /// <summary>Checks whether a new wire from a branch point can end at an existing input port.</summary>
    public bool CanConnectFromWireBranch(string wireId, GridPoint branchPosition, PortRef target)
    {
        try
        {
            (Diagram splitDiagram, BranchElement branch) = SplitWire(wireId, branchPosition);
            _ = splitDiagram.Connect(PortRef.Out(branch.Id), target);
            return true;
        }
        catch (DiagramException)
        {
            return false;
        }
    }

    /// <summary>Splits a wire at a branch point and connects its new output to an existing input as one edit.</summary>
    public bool ConnectFromWireBranch(string wireId, GridPoint branchPosition, PortRef target, out string? error)
    {
        try
        {
            (Diagram changed, BranchElement branch) = SplitWire(wireId, branchPosition);
            changed = changed.Connect(PortRef.Out(branch.Id), target);
            Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, branch.Name));
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Splits a wire and connects a newly inserted block, sum, or output to the new branch.</summary>
    public bool InsertElementOnWireBranch(string wireId, GridPoint branchPosition, EditorTool tool, GridPoint elementPosition, out string? error)
    {
        if (tool is not (EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput))
        {
            error = _texts.EditorConnectDropHint;
            return false;
        }

        try
        {
            (Diagram changed, BranchElement branch) = SplitWire(wireId, branchPosition);
            Element element = tool switch
            {
                EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(changed), elementPosition, null, Orientation.Right),
                EditorTool.AddSum => new SumElement("", Naming.NextSumName(changed), elementPosition, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
                EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(changed), elementPosition),
                _ => throw new InvalidOperationException(_texts.EditorConnectDropHint),
            };
            changed = changed.AddElement(element);
            Element added = changed.Elements[^1];
            changed = changed.Connect(PortRef.Out(branch.Id), PortRef.In(added.Id));
            Apply(_ => changed, string.Format(_texts.EditorHistoryInsertConnectedDescription, added.Name));
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Toggles the sign of one summing-junction input as an undoable edit.</summary>
    public bool ToggleSumInputSign(string elementId, int inputIndex)
    {
        if (Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum
            || inputIndex < 0 || inputIndex >= sum.Inputs.Length)
        {
            return false;
        }

        SumInput input = sum.Inputs[inputIndex];
        SumElement changed = sum with { Inputs = sum.Inputs.SetItem(inputIndex, input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus }) };
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        return true;
    }

    /// <summary>Changes one summing-junction input side as an undoable edit.</summary>
    public bool SetSumInputSide(string elementId, int inputIndex, Side side)
    {
        if (!Enum.IsDefined(side)
            || Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum
            || inputIndex < 0 || inputIndex >= sum.Inputs.Length)
        {
            return false;
        }

        SumElement changed = sum with { Inputs = sum.Inputs.SetItem(inputIndex, sum.Inputs[inputIndex] with { Side = side }) };
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        return true;
    }

    /// <summary>Changes a summing junction's input count, requesting confirmation before disconnecting removed inputs.</summary>
    /// <param name="elementId">The summing junction to update.</param>
    /// <param name="count">The requested number of inputs, from two to four.</param>
    /// <param name="confirmDisconnect">Whether the user confirmed removal of connected inputs.</param>
    /// <param name="requiresConfirmation">True when connected inputs would be removed and need confirmation.</param>
    /// <returns>True when the change was applied.</returns>
    public bool SetSumInputCount(string elementId, int count, bool confirmDisconnect, out bool requiresConfirmation)
    {
        requiresConfirmation = false;
        if (count is < 2 or > 4 || Diagram.Elements.FirstOrDefault(element => element.Id == elementId) is not SumElement sum)
        {
            return false;
        }

        Wire[] removedWires = Diagram.Wires.Where(wire => wire.To.ElementId == elementId
            && wire.To.Direction == PortDirection.Input && wire.To.Index >= count).ToArray();
        if (removedWires.Length > 0 && !confirmDisconnect)
        {
            requiresConfirmation = true;
            return false;
        }

        ImmutableArray<SumInput> inputs = sum.Inputs;
        while (inputs.Length < count)
        {
            Side[] defaultSides = [Side.Left, Side.Bottom, Side.Top, Side.Right];
            inputs = inputs.Add(new SumInput(Sign.Plus, defaultSides[inputs.Length]));
        }

        inputs = inputs.Take(count).ToImmutableArray();
        SumElement changed = sum with { Inputs = inputs };
        Diagram changedDiagram = Diagram;
        foreach (Wire wire in removedWires)
        {
            changedDiagram = changedDiagram.Disconnect(wire.Id);
        }

        changedDiagram = changedDiagram.ReplaceElement(changed);
        Apply(_ => changedDiagram, string.Format(_texts.EditorHistoryEditSumDescription, sum.Name));
        return true;
    }

    /// <summary>Flips selected blocks and summing junctions as one undoable edit.</summary>
    /// <returns>True when at least one selected element was flipped.</returns>
    public bool FlipSelectedElements()
    {
        Element[] selected = Diagram.Elements.Where(element => _selection.Contains(element.Id)
            && (element is BlockElement or SumElement)).ToArray();
        if (selected.Length == 0)
        {
            return false;
        }

        Diagram changed = Diagram;
        foreach (Element element in selected)
        {
            Element flipped = element switch
            {
                BlockElement block => block with { Orientation = block.Orientation.Flip() },
                SumElement sum => sum with { Orientation = sum.Orientation.Flip() },
                _ => element,
            };
            changed = changed.ReplaceElement(flipped);
        }

        Apply(_ => changed, string.Format(_texts.EditorHistoryFlipDescription, string.Join(", ", selected.Select(element => element.Name))));
        return true;
    }

    /// <summary>Sets the size of the selected blocks as one undoable edit.</summary>
    /// <param name="size">The new size.</param>
    /// <returns>True when at least one selected block changed its size.</returns>
    public bool SetSelectedBlockSize(BlockSize size)
    {
        BlockElement[] blocks = [.. Diagram.Elements.OfType<BlockElement>().Where(block => _selection.Contains(block.Id) && block.Size != size)];
        if (blocks.Length == 0)
        {
            return false;
        }

        Diagram changed = Diagram;
        foreach (BlockElement block in blocks)
        {
            changed = changed.ReplaceElement(block with { Size = size });
        }

        Apply(_ => changed, string.Format(_texts.EditorHistoryResizeDescription, string.Join(", ", blocks.Select(block => block.Name))));
        return true;
    }

    /// <summary>Renames an element and records the change for undo.</summary>
    public bool RenameElement(string elementId, string name, out string? error)
    {
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId);
        if (element is null)
        {
            error = _texts.EditorElementMissing;
            return false;
        }

        if (element.Name == name)
        {
            error = null;
            return true;
        }

        try
        {
            Diagram changed = Diagram.Rename(elementId, name);
            Apply(_ => changed, string.Format(_texts.EditorHistoryRenameDescription, element.Name));
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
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
    public bool CommitBlockEdit(string blockId, BlockEditDraft draft, out string? error)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (Diagram.Elements.FirstOrDefault(candidate => candidate.Id == blockId) is not BlockElement block)
        {
            error = _texts.EditorElementMissing;
            return false;
        }

        if (!draft.IsValid)
        {
            error = draft.Preview.Error;
            return false;
        }

        if (block.Name == draft.Name && block.Value == draft.Value)
        {
            error = null;
            return true;
        }

        try
        {
            BlockElement updated = block with { Name = draft.Name, Value = draft.Value };
            Apply(diagram => diagram.ReplaceElement(updated), string.Format(_texts.EditorHistoryEditBlockDescription, block.Name));
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Sets or clears the transfer value of a block, validating it like the edit box does.</summary>
    /// <param name="elementId">Identifier of the block.</param>
    /// <param name="value">The new value, or null/blank for a symbolic block.</param>
    /// <param name="error">The Polish validation message, or null.</param>
    /// <returns>Whether the value is now as requested.</returns>
    public bool SetBlockValue(string elementId, string? value, out string? error)
    {
        if (Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId) is not BlockElement block)
        {
            error = _texts.EditorElementMissing;
            return false;
        }

        string? normalizedValue = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        BlockEditDraft draft = BlockEditDraft.Parse(Diagram, elementId,
            normalizedValue is null ? block.Name : $"{block.Name} = {normalizedValue}", _texts.ExpressionDivideByZero);
        if (!draft.IsValid)
        {
            error = draft.Preview.Error;
            return false;
        }

        if (block.Value == draft.Value)
        {
            error = null;
            return true;
        }

        BlockElement changed = block with { Value = draft.Value };
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryValueDescription, block.Name));
        error = null;
        return true;
    }

    /// <summary>Changes a block or sum orientation and records the change for undo.</summary>
    public bool SetElementOrientation(string elementId, Orientation orientation, out string? error)
    {
        if (!Enum.IsDefined(orientation))
        {
            error = _texts.EditorElementOrientationInvalid;
            return false;
        }

        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId);
        Element? changed = element switch
        {
            BlockElement block => block with { Orientation = orientation },
            SumElement sum => sum with { Orientation = orientation },
            _ => null,
        };
        if (element is null || changed is null)
        {
            error = element is null ? _texts.EditorElementMissing : _texts.EditorElementOrientationInvalid;
            return false;
        }

        if (element == changed)
        {
            error = null;
            return true;
        }

        Apply(diagram => diagram.ReplaceElement(changed), string.Format(_texts.EditorHistoryOrientationDescription, element.Name));
        error = null;
        return true;
    }

    /// <summary>Inserts an input at the cursor or appends a connected quick-chain element after the selection.</summary>
    /// <param name="tool">Input, block, sum, or output to insert.</param>
    /// <param name="cursorPosition">Grid position used when no chain source is selected.</param>
    /// <param name="error">A Polish explanation when the selected source cannot be extended.</param>
    /// <returns>True when the element was added.</returns>
    public bool AddQuickChainElement(EditorTool tool, GridPoint cursorPosition, out string? error)
    {
        if (tool is not (EditorTool.AddInput or EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput))
        {
            error = _texts.EditorQuickChainConnectionError;
            return false;
        }

        Element? selected = _selection.Count == 1
            ? Diagram.Elements.FirstOrDefault(element => _selection.Contains(element.Id))
            : null;
        bool connect = tool != EditorTool.AddInput && selected?.Ports().Any(port => port.Reference.Direction == PortDirection.Output) == true;
        Orientation orientation = selected switch
        {
            BlockElement block => block.Orientation,
            SumElement sum => sum.Orientation,
            _ => Orientation.Right,
        };
        GridPoint position = connect && selected is not null
            ? new GridPoint(checked(selected.Position.X + 8), selected.Position.Y)
            : cursorPosition;
        Element element = tool switch
        {
            EditorTool.AddInput => new InputElement("", Naming.NextInputName(Diagram), position),
            EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(Diagram, orientation), position, null, orientation),
            EditorTool.AddSum => new SumElement("", Naming.NextSumName(Diagram), position,
                [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], orientation),
            EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(Diagram), position),
            _ => throw new InvalidOperationException(_texts.EditorQuickChainConnectionError),
        };

        try
        {
            Diagram changed = Diagram.AddElement(element);
            Element added = changed.Elements[^1];
            if (connect && selected is not null)
            {
                changed = changed.Connect(PortRef.Out(selected.Id), PortRef.In(added.Id));
            }

            Apply(_ => changed, string.Format(_texts.EditorHistoryQuickChainDescription, added.Name));
            SetSelection([added.Id]);
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Creates a negative feedback branch from a selected wire or pickoff node to a summing junction.</summary>
    public bool CreateQuickFeedbackLoop(string? wireId, GridPoint? branchPosition, string? branchElementId, string sumElementId, out string? error)
    {
        if ((wireId is null) == (branchElementId is null)
            || Diagram.Elements.FirstOrDefault(element => element.Id == sumElementId) is not SumElement sum)
        {
            error = _texts.EditorQuickFeedbackSelectionError;
            return false;
        }

        if (wireId is not null && branchPosition is null)
        {
            error = _texts.EditorQuickFeedbackSelectionError;
            return false;
        }

        Diagram changed = Diagram;
        BranchElement branch;
        try
        {
            if (wireId is not null)
            {
                (changed, branch) = SplitWire(wireId, branchPosition!.Value);
            }
            else if (Diagram.Elements.FirstOrDefault(element => element.Id == branchElementId) is BranchElement selectedBranch)
            {
                branch = selectedBranch;
            }
            else
            {
                error = _texts.EditorQuickFeedbackSelectionError;
                return false;
            }

            int inputIndex = Enumerable.Range(0, sum.Inputs.Length).FirstOrDefault(index =>
                sum.Inputs[index].Side == Side.Bottom && changed.IncomingWire(PortRef.In(sum.Id, index)) is null, -1);
            ImmutableArray<SumInput> inputs = sum.Inputs;
            if (inputIndex < 0)
            {
                if (inputs.Length >= 4)
                {
                    error = _texts.EditorQuickFeedbackSumFull;
                    return false;
                }

                inputIndex = inputs.Length;
                inputs = inputs.Add(new SumInput(Sign.Minus, Side.Bottom));
            }
            else
            {
                inputs = inputs.SetItem(inputIndex, new SumInput(Sign.Minus, Side.Bottom));
            }

            SumElement changedSum = sum with { Inputs = inputs };
            changed = changed.ReplaceElement(changedSum);
            BlockElement feedback = new("", Naming.NextBlockName(changed, Orientation.Left),
                new GridPoint(checked(sum.Position.X + 1), checked(sum.Position.Y + 4)), null, Orientation.Left);
            changed = changed.AddElement(feedback);
            feedback = (BlockElement)changed.Elements[^1];
            changed = changed.Connect(PortRef.Out(branch.Id), PortRef.In(feedback.Id));
            changed = changed.Connect(PortRef.Out(feedback.Id), PortRef.In(sum.Id, inputIndex));
            Apply(_ => changed, string.Format(_texts.EditorHistoryQuickFeedbackDescription, feedback.Name, sum.Name));
            SetSelection([feedback.Id]);
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Copies the selected elements and their internal connections as BlokScript.</summary>
    public string? CopySelection()
    {
        if (_selection.IsEmpty)
        {
            return null;
        }

        Diagram fragment = Diagram.Empty;
        foreach (Element element in Diagram.Elements.Where(element => _selection.Contains(element.Id)))
        {
            fragment = fragment.AddElement(element);
        }

        foreach (Wire wire in Diagram.Wires.Where(wire => _selection.Contains(wire.From.ElementId) && _selection.Contains(wire.To.ElementId)))
        {
            fragment = fragment.Connect(wire.From, wire.To);
        }

        foreach ((string name, string expression) in Diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            fragment = fragment.WithValue(name, expression);
        }

        _copiedFragment = fragment;
        string script = BlokScriptPrinter.Print(CreateClipboardDiagram(fragment, _selection));
        if (!string.Equals(script, _copiedScript, StringComparison.Ordinal))
        {
            _pasteCount = 0;
            _pasteScript = script;
        }

        _copiedScript = script;
        return _copiedScript;
    }

    /// <summary>Pastes BlokScript or the last internally copied fragment with fresh names and an offset.</summary>
    public bool PasteSelection(string? script, out string? error)
    {
        if (string.IsNullOrWhiteSpace(script))
        {
            script = _copiedScript;
        }

        if (string.IsNullOrWhiteSpace(script))
        {
            error = _texts.EditorClipboardEmpty;
            return false;
        }

        try
        {
            if (!string.Equals(script, _pasteScript, StringComparison.Ordinal))
            {
                _pasteCount = 0;
                _pasteScript = script;
            }

            Diagram fragment = script == _copiedScript && _copiedFragment is not null
                ? _copiedFragment
                : BlokScriptParser.Parse(script);
            Diagram changed = Diagram;
            foreach ((string name, string expression) in fragment.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (changed.Values.TryGetValue(name, out string? existing) && existing != expression)
                {
                    error = string.Format(_texts.EditorClipboardParameterConflict, name);
                    return false;
                }

                if (existing is null)
                {
                    changed = changed.WithValue(name, expression);
                }
            }

            int offset = checked((_pasteCount + 1) * 2);
            Dictionary<string, string> ids = new(StringComparer.Ordinal);
            List<string> pastedIds = [];
            foreach (Element element in fragment.Elements)
            {
                string name = element switch
                {
                    InputElement => Naming.NextInputName(changed),
                    OutputElement => Naming.NextOutputName(changed),
                    SumElement => Naming.NextSumName(changed),
                    BranchElement => Naming.NextBranchName(changed),
                    BlockElement block => Naming.NextBlockName(changed, block.Orientation),
                    _ => throw new DiagramException(_texts.EditorClipboardInvalid),
                };
                Element pasted = element with
                {
                    Id = string.Empty,
                    Name = name,
                    Position = new GridPoint(checked(element.Position.X + offset), checked(element.Position.Y + offset)),
                };
                changed = changed.AddElement(pasted);
                Element added = changed.Elements[^1];
                ids.Add(element.Id, added.Id);
                pastedIds.Add(added.Id);
            }

            foreach (Wire wire in fragment.Wires)
            {
                changed = changed.Connect(
                    new PortRef(ids[wire.From.ElementId], PortDirection.Output, wire.From.Index),
                    new PortRef(ids[wire.To.ElementId], PortDirection.Input, wire.To.Index));
            }

            Apply(_ => changed, _texts.EditorHistoryPasteDescription);
            SetSelection(pastedIds);
            _pasteCount++;
            error = null;
            return true;
        }
        catch (Exception exception) when (exception is FormatException or DiagramException or OverflowException)
        {
            error = exception is FormatException ? exception.Message : _texts.EditorClipboardInvalid;
            return false;
        }
    }

    /// <summary>Duplicates the selected fragment through the same serialization path as copy and paste.</summary>
    public bool DuplicateSelection(out string? error)
    {
        string? script = CopySelection();
        return PasteSelection(script, out error);
    }

    private Diagram CreateClipboardDiagram(Diagram fragment, ImmutableHashSet<string> selectedIds)
    {
        Diagram clipboard = fragment;
        foreach (Wire wire in Diagram.Wires)
        {
            bool sourceSelected = selectedIds.Contains(wire.From.ElementId);
            bool destinationSelected = selectedIds.Contains(wire.To.ElementId);
            if (sourceSelected == destinationSelected)
            {
                continue;
            }

            if (destinationSelected)
            {
                Element destination = clipboard.Elements.Single(element => element.Id == wire.To.ElementId);
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(destination.Position.X - 3), destination.Position.Y));
                clipboard = clipboard.AddElement(input);
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), wire.To);
            }
            else
            {
                Element source = clipboard.Elements.Single(element => element.Id == wire.From.ElementId);
                OutputElement output = new("", Naming.NextOutputName(clipboard), new GridPoint(checked(source.Position.X + 3), source.Position.Y));
                clipboard = clipboard.AddElement(output);
                clipboard = clipboard.Connect(wire.From, PortRef.In(clipboard.Elements[^1].Id));
            }
        }

        foreach (BlockElement block in clipboard.Elements.OfType<BlockElement>())
        {
            if (clipboard.IncomingWire(PortRef.In(block.Id)) is null)
            {
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(block.Position.X - 3), block.Position.Y));
                clipboard = clipboard.AddElement(input);
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), PortRef.In(block.Id));
            }
        }

        foreach (SumElement sum in clipboard.Elements.OfType<SumElement>())
        {
            if (sum.Inputs.Length > 0 && !Enumerable.Range(0, sum.Inputs.Length).Any(index => clipboard.IncomingWire(PortRef.In(sum.Id, index)) is not null))
            {
                InputElement input = new("", Naming.NextInputName(clipboard), new GridPoint(checked(sum.Position.X - 3), sum.Position.Y));
                clipboard = clipboard.AddElement(input);
                clipboard = clipboard.Connect(PortRef.Out(clipboard.Elements[^1].Id), PortRef.In(sum.Id, 0));
            }
        }

        if (clipboard.Elements.OfType<InputElement>().Any() is false)
        {
            clipboard = clipboard.AddElement(new InputElement("", Naming.NextInputName(clipboard), default));
        }

        if (clipboard.Elements.OfType<OutputElement>().Any() is false)
        {
            Element? source = clipboard.Elements.OfType<BranchElement>().Cast<Element>()
                .Concat(clipboard.Elements.Where(element => element is BlockElement or SumElement or InputElement))
                .FirstOrDefault(element => element is BranchElement || clipboard.OutgoingWires(PortRef.Out(element.Id)).IsEmpty);
            if (source is null)
            {
                Wire wire = clipboard.Wires[0];
                Element originalTarget = clipboard.Elements.Single(element => element.Id == wire.To.ElementId);
                BranchElement branch = new("", Naming.NextBranchName(clipboard), new GridPoint(checked(originalTarget.Position.X - 2), originalTarget.Position.Y));
                clipboard = clipboard.Disconnect(wire.Id).AddElement(branch);
                string branchId = clipboard.Elements[^1].Id;
                clipboard = clipboard.Connect(wire.From, PortRef.In(branchId));
                clipboard = clipboard.Connect(PortRef.Out(branchId), wire.To);
                source = clipboard.Elements[^1];
            }

            OutputElement output = new("", Naming.NextOutputName(clipboard), new GridPoint(checked(source.Position.X + 3), source.Position.Y));
            clipboard = clipboard.AddElement(output);
            clipboard = clipboard.Connect(PortRef.Out(source.Id), PortRef.In(clipboard.Elements[^1].Id));
        }

        foreach (OutputElement output in clipboard.Elements.OfType<OutputElement>())
        {
            if (clipboard.IncomingWire(PortRef.In(output.Id)) is null)
            {
                InputElement? freeInput = clipboard.Elements.OfType<InputElement>()
                    .FirstOrDefault(input => clipboard.OutgoingWires(PortRef.Out(input.Id)).IsEmpty);
                if (freeInput is null)
                {
                    freeInput = new InputElement("", Naming.NextInputName(clipboard), new GridPoint(checked(output.Position.X - 3), output.Position.Y));
                    clipboard = clipboard.AddElement(freeInput);
                    freeInput = (InputElement)clipboard.Elements[^1];
                }

                clipboard = clipboard.Connect(PortRef.Out(freeInput.Id), PortRef.In(output.Id));
            }
        }

        return clipboard;
    }

    private (Diagram Diagram, BranchElement Branch) SplitWire(string wireId, GridPoint position)
    {
        Wire wire = Diagram.Wires.FirstOrDefault(candidate => candidate.Id == wireId)
            ?? throw new DiagramException(_texts.EditorConnectMissingPort);
        BranchElement branch = new("", Naming.NextBranchName(Diagram), position);
        Diagram changed = Diagram.Disconnect(wire.Id).AddElement(branch);
        branch = (BranchElement)changed.Elements[^1];
        changed = changed.Connect(wire.From, PortRef.In(branch.Id));
        changed = changed.Connect(PortRef.Out(branch.Id), wire.To);
        return (changed, branch);
    }

    /// <summary>Cancels a wire connection that has not been dropped on a valid target.</summary>
    public void CancelConnection()
    {
        if (ConnectionStart is null)
        {
            return;
        }

        ConnectionStart = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Sets the active interaction mode.</summary>
    public void SetTool(EditorTool tool)
    {
        if (!Enum.IsDefined(tool))
        {
            throw new ArgumentOutOfRangeException(nameof(tool), "Wybrane narzędzie edytora jest nieobsługiwane.");
        }

        if (Tool == tool)
        {
            return;
        }

        Tool = tool;
        BreakMerge();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Creates an element of the active placement tool at a snapped grid position.</summary>
    /// <param name="position">Position on the diagram grid.</param>
    /// <returns>The element added to the diagram.</returns>
    public Element PlaceElement(GridPoint position)
    {
        Element element = CreateElement(Diagram, Tool, position, "");

        Apply(diagram => diagram.AddElement(element), string.Format(_texts.EditorHistoryAddDescription, element.Name));
        return Diagram.Elements[^1];
    }

    /// <summary>
    /// The tidy position for an element of the active placement tool when the mouse is at <paramref name="cursor"/>
    /// (see <see cref="PlacementTidy"/>); the cursor itself when the tool places nothing.
    /// </summary>
    /// <param name="cursor">The grid point under the mouse.</param>
    public GridPoint TidyPosition(GridPoint cursor) => CreatePreviewElement(default) is Element prototype
        ? PlacementTidy.Position(Diagram, prototype, cursor)
        : cursor;

    /// <summary>Creates a non-persistent element preview using the next available conventional name.</summary>
    /// <param name="position">Position on the diagram grid.</param>
    /// <returns>The preview element, or null when the current tool does not place elements.</returns>
    public Element? CreatePreviewElement(GridPoint position) => IsPlacementTool(Tool)
        ? CreateElement(Diagram, Tool, position, "preview")
        : null;

    /// <summary>Restores the diagram before the most recent edit.</summary>
    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            return false;
        }

        HistoryEntry entry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(entry);
        Diagram = entry.Before;
        _selection = _selection.Intersect(Diagram.Elements.Select(element => element.Id));
        BreakMerge();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Reapplies the most recently undone edit.</summary>
    public bool Redo()
    {
        if (_redo.Count == 0)
        {
            return false;
        }

        HistoryEntry entry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(entry);
        Diagram = entry.After;
        _selection = _selection.Intersect(Diagram.Elements.Select(element => element.Id));
        BreakMerge();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void BreakMerge()
    {
        if (_undo.Count > 0 && _undo[^1].MergeKey is not null)
        {
            _undo[^1] = _undo[^1] with { MergeKey = null };
        }
    }

    private static bool Intersects(GridRectangle first, GridRectangle second) =>
        first.X <= second.Right && first.Right >= second.X
        && first.Y <= second.Bottom && first.Bottom >= second.Y;

    private static Diagram RemoveUnneededBranches(Diagram diagram)
    {
        while (true)
        {
            BranchElement? branch = diagram.Elements.OfType<BranchElement>().FirstOrDefault(candidate =>
                diagram.IncomingWire(PortRef.In(candidate.Id)) is null
                || diagram.OutgoingWires(PortRef.Out(candidate.Id)).Length <= 1);
            if (branch is null)
            {
                return diagram;
            }

            Wire? incoming = diagram.IncomingWire(PortRef.In(branch.Id));
            ImmutableArray<Wire> outgoing = diagram.OutgoingWires(PortRef.Out(branch.Id));
            if (incoming is null || outgoing.Length == 0)
            {
                diagram = diagram.RemoveElement(branch.Id);
                continue;
            }

            Wire remainingOutput = outgoing[0];
            diagram = diagram.Disconnect(incoming.Id).Disconnect(remainingOutput.Id).RemoveElement(branch.Id);
            diagram = diagram.Connect(incoming.From, remainingOutput.To);
        }
    }

    private static Element CreateElement(Diagram diagram, EditorTool tool, GridPoint position, string id) => tool switch
    {
        EditorTool.AddInput => new InputElement(id, Naming.NextInputName(diagram), position),
        EditorTool.AddOutput => new OutputElement(id, Naming.NextOutputName(diagram), position),
        EditorTool.AddBlock => new BlockElement(id, Naming.NextBlockName(diagram), position, null, Orientation.Right),
            EditorTool.AddSum => new SumElement(id, Naming.NextSumName(diagram), position, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
        EditorTool.AddBranch => new BranchElement(id, Naming.NextBranchName(diagram), position),
        _ => throw new InvalidOperationException("Najpierw wybierz narzędzie wstawiania z palety."),
    };

    private static bool IsPlacementTool(EditorTool tool) => tool is
        EditorTool.AddInput or EditorTool.AddOutput or EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddBranch;

    private sealed record HistoryEntry(Diagram Before, Diagram After, string Description, string? MergeKey);
}
