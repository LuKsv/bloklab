using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Web.State;

/// <summary>Mutable editor session over immutable diagram snapshots.</summary>
public sealed class EditorState
{
    private const int HistoryLimit = 200;
    private readonly List<HistoryEntry> _undo = [];
    private readonly List<HistoryEntry> _redo = [];
    private ImmutableHashSet<string> _selection = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);

    /// <summary>Raised after the diagram, selection, tool, or history changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The diagram currently being edited.</summary>
    public Diagram Diagram { get; private set; } = Diagram.Empty;

    /// <summary>Ids of currently selected diagram elements.</summary>
    public ImmutableHashSet<string> Selection => _selection;

    /// <summary>The currently active interaction mode.</summary>
    public EditorTool Tool { get; private set; } = EditorTool.Select;

    /// <summary>Whether an earlier edit can be restored.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>Whether an undone edit can be restored again.</summary>
    public bool CanRedo => _redo.Count > 0;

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
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces the current selection with existing element ids.</summary>
    public void SetSelection(IEnumerable<string> elementIds)
    {
        ArgumentNullException.ThrowIfNull(elementIds);
        ImmutableHashSet<string> selection = elementIds
            .Where(id => Diagram.Elements.Any(element => element.Id == id))
            .ToImmutableHashSet(StringComparer.Ordinal);
        if (_selection.SetEquals(selection))
        {
            return;
        }

        _selection = selection;
        BreakMerge();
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

    private sealed record HistoryEntry(Diagram Before, Diagram After, string Description, string? MergeKey);
}
