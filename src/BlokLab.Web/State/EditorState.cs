using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Web.State;

/// <summary>Mutable editor session over immutable diagram snapshots.</summary>
public sealed class EditorState
{
    private const int HistoryLimit = 200;
    private readonly List<HistoryEntry> _undo = [];
    private readonly List<HistoryEntry> _redo = [];
    private ImmutableHashSet<string> _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);
    private string? _selectedWireId;
    private GridPoint? _selectedWirePosition;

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
    public void MoveSelectionBy(GridPoint delta, string mergeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mergeKey);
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
        }, string.Format(Ui.EditorHistoryMoveDescription, string.Join(", ", Diagram.Elements
            .Where(element => _selection.Contains(element.Id))
            .Select(element => element.Name))), mergeKey);
    }

    /// <summary>Deletes the selected elements and their connected wires as one undoable edit.</summary>
    public void DeleteSelection()
    {
        if (_selection.IsEmpty)
        {
            return;
        }

        string[] selectedIds = Diagram.Elements
            .Where(element => _selection.Contains(element.Id))
            .Select(element => element.Id)
            .ToArray();
        Diagram changed = Diagram;
        foreach (string elementId in selectedIds)
        {
            if (changed.Elements.Any(element => element.Id == elementId))
            {
                changed = changed.RemoveElement(elementId);
            }
        }

        changed = RemoveUnneededBranches(changed);
        Apply(_ => changed, Ui.EditorHistoryDeleteDescription);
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
            error = Ui.EditorConnectMissingPort;
            return false;
        }

        if (port.Direction == PortDirection.Input && Diagram.IncomingWire(port) is not null)
        {
            error = Ui.EditorConnectInputOccupied;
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
            error = Ui.EditorConnectNoActiveConnection;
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
        Apply(diagram => diagram.Connect(from, to), string.Format(Ui.EditorHistoryConnectDescription, source.Name, destination.Name));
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
            error = Ui.EditorConnectNoActiveConnection;
            return false;
        }

        if (tool is not (EditorTool.AddBlock or EditorTool.AddSum or EditorTool.AddOutput)
            || (start.Direction == PortDirection.Input && tool == EditorTool.AddOutput))
        {
            error = start.Direction == PortDirection.Input ? Ui.EditorQuickMenuOutputUnavailable : Ui.EditorConnectDropHint;
            return false;
        }

        Element element = tool switch
        {
            EditorTool.AddBlock => new BlockElement("", Naming.NextBlockName(Diagram), position, null, Orientation.Right),
            EditorTool.AddSum => new SumElement("", Naming.NextSumName(Diagram), position, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right),
            EditorTool.AddOutput => new OutputElement("", Naming.NextOutputName(Diagram), position),
            _ => throw new InvalidOperationException(Ui.EditorConnectDropHint),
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
        Apply(_ => changed, string.Format(Ui.EditorHistoryInsertConnectedDescription, added.Name));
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
            Apply(_ => changed, string.Format(Ui.EditorHistoryInsertConnectedDescription, branch.Name));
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
            error = Ui.EditorConnectDropHint;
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
                _ => throw new InvalidOperationException(Ui.EditorConnectDropHint),
            };
            changed = changed.AddElement(element);
            Element added = changed.Elements[^1];
            changed = changed.Connect(PortRef.Out(branch.Id), PortRef.In(added.Id));
            Apply(_ => changed, string.Format(Ui.EditorHistoryInsertConnectedDescription, added.Name));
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
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(Ui.EditorHistoryEditSumDescription, sum.Name));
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
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(Ui.EditorHistoryEditSumDescription, sum.Name));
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
        Apply(_ => changedDiagram, string.Format(Ui.EditorHistoryEditSumDescription, sum.Name));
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

        Apply(_ => changed, string.Format(Ui.EditorHistoryFlipDescription, string.Join(", ", selected.Select(element => element.Name))));
        return true;
    }

    /// <summary>Renames an element and records the change for undo.</summary>
    public bool RenameElement(string elementId, string name, out string? error)
    {
        Element? element = Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId);
        if (element is null)
        {
            error = Ui.EditorElementMissing;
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
            Apply(_ => changed, string.Format(Ui.EditorHistoryRenameDescription, element.Name));
            error = null;
            return true;
        }
        catch (DiagramException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    /// <summary>Changes a block's transfer expression after parsing it successfully.</summary>
    public bool SetBlockValue(string elementId, string? value, out string? error)
    {
        if (Diagram.Elements.FirstOrDefault(candidate => candidate.Id == elementId) is not BlockElement block)
        {
            error = Ui.EditorElementMissing;
            return false;
        }

        string? normalizedValue = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        BlockEditDraft draft = BlockEditDraft.Parse(Diagram, elementId,
            normalizedValue is null ? block.Name : $"{block.Name} = {normalizedValue}");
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
        Apply(diagram => diagram.ReplaceElement(changed), string.Format(Ui.EditorHistoryValueDescription, block.Name));
        error = null;
        return true;
    }

    /// <summary>Changes a block or sum orientation and records the change for undo.</summary>
    public bool SetElementOrientation(string elementId, Orientation orientation, out string? error)
    {
        if (!Enum.IsDefined(orientation))
        {
            error = Ui.EditorElementOrientationInvalid;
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
            error = element is null ? Ui.EditorElementMissing : Ui.EditorElementOrientationInvalid;
            return false;
        }

        if (element == changed)
        {
            error = null;
            return true;
        }

        Apply(diagram => diagram.ReplaceElement(changed), string.Format(Ui.EditorHistoryOrientationDescription, element.Name));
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
            error = Ui.EditorQuickChainConnectionError;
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
            _ => throw new InvalidOperationException(Ui.EditorQuickChainConnectionError),
        };

        try
        {
            Diagram changed = Diagram.AddElement(element);
            Element added = changed.Elements[^1];
            if (connect && selected is not null)
            {
                changed = changed.Connect(PortRef.Out(selected.Id), PortRef.In(added.Id));
            }

            Apply(_ => changed, string.Format(Ui.EditorHistoryQuickChainDescription, added.Name));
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
            error = Ui.EditorQuickFeedbackSelectionError;
            return false;
        }

        if (wireId is not null && branchPosition is null)
        {
            error = Ui.EditorQuickFeedbackSelectionError;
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
                error = Ui.EditorQuickFeedbackSelectionError;
                return false;
            }

            int inputIndex = Enumerable.Range(0, sum.Inputs.Length).FirstOrDefault(index =>
                sum.Inputs[index].Side == Side.Bottom && changed.IncomingWire(PortRef.In(sum.Id, index)) is null, -1);
            ImmutableArray<SumInput> inputs = sum.Inputs;
            if (inputIndex < 0)
            {
                if (inputs.Length >= 4)
                {
                    error = Ui.EditorQuickFeedbackSumFull;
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
            Apply(_ => changed, string.Format(Ui.EditorHistoryQuickFeedbackDescription, feedback.Name, sum.Name));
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

    private (Diagram Diagram, BranchElement Branch) SplitWire(string wireId, GridPoint position)
    {
        Wire wire = Diagram.Wires.FirstOrDefault(candidate => candidate.Id == wireId)
            ?? throw new DiagramException(Ui.EditorConnectMissingPort);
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

        Apply(diagram => diagram.AddElement(element), string.Format(Ui.EditorHistoryAddDescription, element.Name));
        return Diagram.Elements[^1];
    }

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
