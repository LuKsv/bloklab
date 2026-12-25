// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>
/// Runs animations: every call of <see cref="Advance"/> gives each running animation its next frame with the eased progress
/// (0 to 1). The time comes from outside (<see cref="AnimationClock"/> in the program, the test in tests), so the order and
/// the number of frames are exact. With animations switched off an animation ends at once with the final frame.
/// </summary>
// Prowadzi animacje (klatki od 0 do 1).
public sealed class Animator
{
    // Czy włączone.
    private readonly Func<bool> _enabled;
    // Trwające.
    private readonly List<AnimationHandle> _running = [];

    /// <summary>An animator that animates only while <paramref name="enabled"/> returns true.</summary>
    // Konstruktor.
    public Animator(Func<bool> enabled)
    {
        // Funkcja nie może być null.
        ArgumentNullException.ThrowIfNull(enabled);
        // Zapamiętujemy.
        _enabled = enabled;
    }

    /// <summary>The animator of the program: follows <see cref="AnimationPolicy.Enabled"/>.</summary>
    // Wspólny dla programu.
    public static Animator Shared { get; } = new(() => AnimationPolicy.Enabled);

    /// <summary>Whether some animation still runs.</summary>
    // Czy coś trwa.
    public bool IsBusy => _running.Any(handle => handle.IsRunning);

    /// <summary>Starts an animation of <paramref name="durationMs"/> milliseconds.</summary>
    /// <param name="durationMs">Length in milliseconds; not more than 0 means "at once".</param>
    /// <param name="easing">The curve.</param>
    /// <param name="frame">Called with the eased progress, ending with exactly 1.</param>
    /// <param name="completed">Called once after the last frame (not after a cancel).</param>
    // Zaczyna animację.
    public AnimationHandle Start(double durationMs, Easing easing, Action<double> frame, Action? completed = null)
    {
        // Klatka nie może być null.
        ArgumentNullException.ThrowIfNull(frame);
        // Uchwyt.
        var handle = new AnimationHandle(durationMs, easing, frame, completed);
        // Zero czasu albo wyłączone…
        if (durationMs <= 0 || !_enabled())
        {
            // …od razu koniec…
            handle.IsRunning = false;
            // …ostatnia klatka…
            frame(1);
            // …koniec…
            completed?.Invoke();
            // …uchwyt.
            return handle;
        }

        // Pierwsza klatka.
        frame(0);
        // Dodajemy.
        _running.Add(handle);
        // Uchwyt.
        return handle;
    }

    /// <summary>Moves every running animation forward by <paramref name="elapsed"/> and gives it its frame.</summary>
    // Przesuwa czas.
    public void Advance(TimeSpan elapsed)
    {
        // Dla każdej animacji…
        foreach (AnimationHandle handle in _running.ToArray())
        {
            // …przerwana…
            if (!handle.IsRunning)
            {
                // …pomijamy…
                continue;
            }

            // …czas…
            handle.ElapsedMs += elapsed.TotalMilliseconds;
            // …minął…
            if (handle.ElapsedMs >= handle.DurationMs)
            {
                // …koniec…
                handle.IsRunning = false;
                // …ostatnia klatka…
                handle.Frame(1);
                // …zdarzenie końca…
                handle.Completed?.Invoke();
            }
            // …inaczej…
            else
            {
                // …klatka z krzywej.
                handle.Frame(EasingCurves.Apply(handle.Easing, handle.ElapsedMs / handle.DurationMs));
            }
        }

        // Usuwamy skończone.
        _running.RemoveAll(handle => !handle.IsRunning);
    }

    /// <summary>Stops every running animation without frames or callbacks.</summary>
    // Przerywa wszystkie.
    public void CancelAll()
    {
        // Dla każdej…
        foreach (AnimationHandle handle in _running)
        {
            // …przerywamy.
            handle.Cancel();
        }

        // Czyścimy.
        _running.Clear();
    }
}
