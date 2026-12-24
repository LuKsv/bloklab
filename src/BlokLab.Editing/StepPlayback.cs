// Biblioteka schematów z silnika.
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// The playback of a step-by-step solution on the canvas (docs/UX.md §4): the diagram of step N shown read only,
/// moving between steps, and a switch between the diagram before and after the step.
/// </summary>
// Odtwarzanie kroków rozwiązania na płótnie (rysunek po każdym kroku).
public sealed class StepPlayback
{
    // Odtwarzane rozwiązanie.
    private Solution? _solution;
    // Numery kroków, które mają rysunek.
    private int[] _frames = [];
    // Bieżąca pozycja.
    private int _position;

    /// <summary>Raised when playback starts, moves, switches before/after or stops.</summary>
    // Zdarzenie: stan się zmienił.
    public event EventHandler? Changed;

    /// <summary>Whether the canvas shows a step instead of the editable diagram.</summary>
    // Czy odtwarzanie trwa.
    public bool Active => _solution is not null;

    /// <summary>The solution being played, or null.</summary>
    // Odtwarzane rozwiązanie.
    public Solution? Solution => _solution;

    /// <summary>Zero-based position of the step shown, among the steps that have a diagram.</summary>
    // Bieżąca pozycja.
    public int Position => _position;

    /// <summary>Number of steps with a diagram.</summary>
    // Liczba klatek.
    public int Count => _frames.Length;

    /// <summary>The step shown, or null when not playing.</summary>
    // Bieżący krok.
    public SolutionStep? Step => _solution is null ? null : _solution.Steps[_frames[_position]];

    /// <summary>Whether the diagram before the step is shown instead of the one after it.</summary>
    // Czy pokazać schemat sprzed kroku.
    public bool ShowBefore { get; private set; }

    /// <summary>Whether there is a step before the one shown.</summary>
    // Czy można cofnąć.
    public bool CanGoBack => Active && _position > 0;

    /// <summary>Whether there is a step after the one shown.</summary>
    // Czy można iść dalej.
    public bool CanGoForward => Active && _position < _frames.Length - 1;

    /// <summary>The diagram to draw: after the step, or before it when <see cref="ShowBefore"/> is set (the first step has no earlier diagram).</summary>
    // Schemat do pokazania.
    public Diagram? Diagram
    {
        // Odczyt.
        get
        {
            // Brak odtwarzania…
            if (_solution is null)
            {
                // …brak schematu.
                return null;
            }

            // Poprzednia klatka (przed krokiem) albo bieżąca.
            int frame = ShowBefore && _position > 0 ? _frames[_position - 1] : _frames[_position];
            // Rysunek tej klatki.
            return (Diagram?)_solution.Steps[frame].Snapshot;
        }
    }

    /// <summary>Starts playing <paramref name="solution"/> at the step with index <paramref name="stepIndex"/> (an index into its steps).</summary>
    /// <returns>False when the solution has no steps with a diagram.</returns>
    // Zaczyna odtwarzanie od danego kroku.
    public bool Start(Solution solution, int stepIndex = 0)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Kroki z rysunkiem.
        int[] frames = [.. Enumerable.Range(0, solution.Steps.Length).Where(index => solution.Steps[index].Snapshot is Diagram)];
        // Brak rysunków…
        if (frames.Length == 0)
        {
            // …nie da się odtworzyć.
            return false;
        }

        // Zapamiętujemy rozwiązanie.
        _solution = solution;
        // Klatki.
        _frames = frames;
        // Pierwsza klatka od danego kroku (albo ostatnia).
        _position = Math.Max(0, Array.FindIndex(frames, index => index >= stepIndex) is int found and >= 0 ? found : frames.Length - 1);
        // Pokazujemy stan po kroku.
        ShowBefore = false;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <summary>Shows the next step; does nothing at the last one.</summary>
    // Następna klatka.
    public void Next() => MoveTo(_position + 1);

    /// <summary>Shows the previous step; does nothing at the first one.</summary>
    // Poprzednia klatka.
    public void Previous() => MoveTo(_position - 1);

    /// <summary>Switches between the diagram before and after the step.</summary>
    // Przełącza widok przed/po kroku.
    public void ToggleBefore()
    {
        // Brak odtwarzania…
        if (!Active)
        {
            // …nic nie robimy.
            return;
        }

        // Przełączamy.
        ShowBefore = !ShowBefore;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops playing and returns the canvas to editing.</summary>
    // Kończy odtwarzanie.
    public void Close()
    {
        // Brak odtwarzania…
        if (!Active)
        {
            // …nic nie robimy.
            return;
        }

        // Brak rozwiązania.
        _solution = null;
        // Brak klatek.
        _frames = [];
        // Pozycja 0.
        _position = 0;
        // Stan po kroku.
        ShowBefore = false;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Przechodzi do klatki.
    private void MoveTo(int position)
    {
        // Brak odtwarzania albo zła pozycja…
        if (!Active || position < 0 || position >= _frames.Length)
        {
            // …nic nie robimy.
            return;
        }

        // Zapamiętujemy.
        _position = position;
        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
