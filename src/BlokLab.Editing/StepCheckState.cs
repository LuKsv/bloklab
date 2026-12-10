using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Reduction;

namespace BlokLab.Editing;

/// <summary>
/// The student's own steps (docs/UX.md §4, F20, F21): a copy of the diagram in a new version tab ("Mój krok"), the check
/// of that version against the previous one with the diagnosis of a typical mistake, and the hint for the next step shown
/// level by level (rule, elements, the whole step). Any edit of the diagram makes the verdict and the hint out of date.
/// </summary>
public sealed class StepCheckState
{
    /// <summary>The highest hint level: the rule, then the elements, then the whole step.</summary>
    public const int MaxHintLevel = 3;

    private readonly EditorState _editor;
    private Diagram? _checkedDiagram;
    private Diagram? _hintDiagram;

    /// <summary>A state that checks the versions of <paramref name="editor"/>.</summary>
    public StepCheckState(EditorState editor)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _editor.Changed += OnEditorChanged;
    }

    /// <summary>Raised when the verdict or the hint changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The verdict on the version being edited, or null.</summary>
    public StepDiagnosis? Diagnosis { get; private set; }

    /// <summary>Why the version could not be checked (an invalid diagram), or null.</summary>
    public string? Error { get; private set; }

    /// <summary>How much of the hint is shown: 0 nothing, 1 the rule, 2 plus the elements, 3 the whole step.</summary>
    public int HintLevel { get; private set; }

    /// <summary>The next step the program would make, or null (nothing left to do or no input and output).</summary>
    public ReductionStep? HintStep { get; private set; }

    /// <summary>Whether "Sprawdź" can be used: only a version after the first has an earlier one to compare with.</summary>
    public bool CanCheck => _editor.ActiveVersion > 0;

    /// <summary>Adds a version that copies the current diagram ("Mój krok") and makes it active.</summary>
    public void AddVersion()
    {
        _editor.AddVersion();
        Clear();
    }

    /// <summary>Switches to the version with <paramref name="index"/>.</summary>
    /// <returns>False when there is no such version or it is already active.</returns>
    public bool SelectVersion(int index)
    {
        bool changed = _editor.SelectVersion(index);
        Clear();
        return changed;
    }

    /// <summary>Compares the version being edited with the one before it; the first changed signal is highlighted.</summary>
    public void Check()
    {
        if (!CanCheck)
        {
            return;
        }

        Diagram previous = _editor.ToDocument().Versions[_editor.ActiveVersion - 1].Diagram;
        _checkedDiagram = _editor.Diagram;
        try
        {
            Diagnosis = StepDiagnoser.Diagnose(previous, _editor.Diagram);
            Error = null;
            string? id = Diagnosis.ElementId;
            _editor.SetHighlights(id is not null && _editor.Diagram.Elements.Any(element => element.Id == id)
                ? [new DiagramHighlight([id], [], HighlightStyle.Affected)]
                : []);
        }
        catch (DiagramException exception)
        {
            Diagnosis = null;
            Error = exception.Message;
            _editor.SetHighlights([]);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The first press shows the rule of the next step, the next presses add the elements and the whole step.</summary>
    public void ShowHint()
    {
        if (HintLevel == 0 || !ReferenceEquals(_hintDiagram, _editor.Diagram))
        {
            _hintDiagram = _editor.Diagram;
            HintLevel = 1;
            string? input = _editor.Diagram.Elements.OfType<InputElement>().FirstOrDefault()?.Name;
            string? output = _editor.Diagram.Elements.OfType<OutputElement>().FirstOrDefault()?.Name;
            try
            {
                HintStep = input is null || output is null ? null : StepHint.Next(_editor.Diagram, input, output);
            }
            catch (DiagramException)
            {
                HintStep = null;
            }
        }
        else
        {
            HintLevel = Math.Min(MaxHintLevel, HintLevel + 1);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Drops the verdict, the hint and the highlight of the checked element.</summary>
    public void Clear()
    {
        bool had = Diagnosis is not null || Error is not null || HintLevel > 0;
        Diagnosis = null;
        Error = null;
        _checkedDiagram = null;
        HintLevel = 0;
        HintStep = null;
        _hintDiagram = null;
        _editor.SetHighlights([]);
        if (had)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        bool staleHint = HintLevel > 0 && !ReferenceEquals(_hintDiagram, _editor.Diagram);
        bool staleVerdict = _checkedDiagram is not null && !ReferenceEquals(_checkedDiagram, _editor.Diagram);
        if (!staleHint && !staleVerdict)
        {
            return;
        }

        if (staleHint)
        {
            HintLevel = 0;
            HintStep = null;
            _hintDiagram = null;
        }

        if (staleVerdict)
        {
            Diagnosis = null;
            Error = null;
            _checkedDiagram = null;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
