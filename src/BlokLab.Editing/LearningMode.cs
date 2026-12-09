using BlokLab.Engine.Solutions;

namespace BlokLab.Editing;

/// <summary>
/// The learning mode of the step-by-step tab (docs/UX.md §5): the steps are hidden and shown one at a time,
/// so the student can try each step before seeing it.
/// </summary>
public sealed class LearningMode
{
    private readonly Dictionary<Solution, int> _revealed = [];

    /// <summary>Raised when the mode is switched or another step is revealed.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether the steps are hidden until revealed.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Switches the mode; every solution starts again from its first step.</summary>
    public void Toggle()
    {
        Enabled = !Enabled;
        _revealed.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>How many steps of <paramref name="solution"/> are visible: all when the mode is off, otherwise the revealed ones (at least the first).</summary>
    public int VisibleCount(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        return !Enabled ? solution.Steps.Length : Math.Min(solution.Steps.Length, _revealed.GetValueOrDefault(solution, 1));
    }

    /// <summary>Whether every step of <paramref name="solution"/> is visible (so its result may be shown).</summary>
    public bool IsComplete(Solution solution) => VisibleCount(solution) >= solution.Steps.Length;

    /// <summary>Shows the next hidden step of <paramref name="solution"/>.</summary>
    public void RevealNext(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        if (!Enabled || IsComplete(solution))
        {
            return;
        }

        _revealed[solution] = VisibleCount(solution) + 1;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
