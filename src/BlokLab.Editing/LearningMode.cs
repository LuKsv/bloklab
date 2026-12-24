// Biblioteka rozwiązań z silnika.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// The learning mode of the step-by-step tab (docs/UX.md §5): the steps are hidden and shown one at a time,
/// so the student can try each step before seeing it.
/// </summary>
// Tryb nauki: kroki rozwiązania odsłaniane po jednym.
public sealed class LearningMode
{
    // Ile kroków odsłonięto w każdym rozwiązaniu.
    private readonly Dictionary<Solution, int> _revealed = [];

    /// <summary>Raised when the mode is switched or another step is revealed.</summary>
    // Zdarzenie: stan się zmienił (okno odświeża widok).
    public event EventHandler? Changed;

    /// <summary>Whether the steps are hidden until revealed.</summary>
    // Czy tryb jest włączony.
    public bool Enabled { get; private set; }

    /// <summary>Switches the mode; every solution starts again from its first step.</summary>
    // Włącza albo wyłącza tryb.
    public void Toggle()
    {
        // Przełączamy.
        Enabled = !Enabled;
        // Zapominamy odsłonięte kroki.
        _revealed.Clear();
        // Powiadamiamy o zmianie.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>How many steps of <paramref name="solution"/> are visible: all when the mode is off, otherwise the revealed ones (at least the first).</summary>
    // Ile kroków widać.
    public int VisibleCount(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Tryb wyłączony: wszystkie; włączony: odsłonięte (co najmniej 1).
        return !Enabled ? solution.Steps.Length : Math.Min(solution.Steps.Length, _revealed.GetValueOrDefault(solution, 1));
    }

    /// <summary>Whether every step of <paramref name="solution"/> is visible (so its result may be shown).</summary>
    // Czy widać już wszystkie kroki.
    public bool IsComplete(Solution solution) => VisibleCount(solution) >= solution.Steps.Length;

    /// <summary>Shows the next hidden step of <paramref name="solution"/>.</summary>
    // Odsłania następny krok.
    public void RevealNext(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Tryb wyłączony albo wszystko widać…
        if (!Enabled || IsComplete(solution))
        {
            // …nic nie robimy.
            return;
        }

        // Jeden krok więcej.
        _revealed[solution] = VisibleCount(solution) + 1;
        // Powiadamiamy o zmianie.
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
