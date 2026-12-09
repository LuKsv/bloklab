using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Editing;

/// <summary>
/// The playback of a step-by-step solution on the canvas (docs/UX.md §4): the diagram of step N shown read only,
/// moving between steps, and a switch between the diagram before and after the step.
/// </summary>
public sealed class StepPlayback
{
    private Solution? _solution;
    private int[] _frames = [];
    private int _position;

    /// <summary>Raised when playback starts, moves, switches before/after or stops.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether the canvas shows a step instead of the editable diagram.</summary>
    public bool Active => _solution is not null;

    /// <summary>The solution being played, or null.</summary>
    public Solution? Solution => _solution;

    /// <summary>Zero-based position of the step shown, among the steps that have a diagram.</summary>
    public int Position => _position;

    /// <summary>Number of steps with a diagram.</summary>
    public int Count => _frames.Length;

    /// <summary>The step shown, or null when not playing.</summary>
    public SolutionStep? Step => _solution is null ? null : _solution.Steps[_frames[_position]];

    /// <summary>Whether the diagram before the step is shown instead of the one after it.</summary>
    public bool ShowBefore { get; private set; }

    /// <summary>Whether there is a step before the one shown.</summary>
    public bool CanGoBack => Active && _position > 0;

    /// <summary>Whether there is a step after the one shown.</summary>
    public bool CanGoForward => Active && _position < _frames.Length - 1;

    /// <summary>The diagram to draw: after the step, or before it when <see cref="ShowBefore"/> is set (the first step has no earlier diagram).</summary>
    public Diagram? Diagram
    {
        get
        {
            if (_solution is null)
            {
                return null;
            }

            int frame = ShowBefore && _position > 0 ? _frames[_position - 1] : _frames[_position];
            return (Diagram?)_solution.Steps[frame].Snapshot;
        }
    }

    /// <summary>Starts playing <paramref name="solution"/> at the step with index <paramref name="stepIndex"/> (an index into its steps).</summary>
    /// <returns>False when the solution has no steps with a diagram.</returns>
    public bool Start(Solution solution, int stepIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(solution);
        int[] frames = [.. Enumerable.Range(0, solution.Steps.Length).Where(index => solution.Steps[index].Snapshot is Diagram)];
        if (frames.Length == 0)
        {
            return false;
        }

        _solution = solution;
        _frames = frames;
        _position = Math.Max(0, Array.FindIndex(frames, index => index >= stepIndex) is int found and >= 0 ? found : frames.Length - 1);
        ShowBefore = false;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Shows the next step; does nothing at the last one.</summary>
    public void Next() => MoveTo(_position + 1);

    /// <summary>Shows the previous step; does nothing at the first one.</summary>
    public void Previous() => MoveTo(_position - 1);

    /// <summary>Switches between the diagram before and after the step.</summary>
    public void ToggleBefore()
    {
        if (!Active)
        {
            return;
        }

        ShowBefore = !ShowBefore;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops playing and returns the canvas to editing.</summary>
    public void Close()
    {
        if (!Active)
        {
            return;
        }

        _solution = null;
        _frames = [];
        _position = 0;
        ShowBefore = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void MoveTo(int position)
    {
        if (!Active || position < 0 || position >= _frames.Length)
        {
            return;
        }

        _position = position;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
