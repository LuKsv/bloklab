// Przestrzeń nazw powiadomień.
namespace BlokLab.WinForms.Toasts;

/// <summary>
/// The line of messages (UX-023): one is shown at a time, the next appears when it ends. The time comes from outside
/// (<see cref="Advance"/>), so the order and the lengths are exact in tests. A message equal to the one shown only
/// restarts its time, so a repeated „Zapisano” does not pile up.
/// </summary>
// Kolejka powiadomień (jedno widoczne, reszta czeka).
public sealed class ToastQueue
{
    /// <summary>How long a message stays by default, in milliseconds.</summary>
    // Domyślny czas.
    public const int DefaultDurationMs = 3500;

    /// <summary>The most messages kept waiting; the oldest waiting ones are dropped beyond it.</summary>
    // Najwięcej czekających.
    public const int MaxWaiting = 5;

    // Czekające.
    private readonly Queue<Toast> _waiting = new();
    // Czas pokazywania.
    private double _shownMs;

    /// <summary>Raised when the message shown changes (appears, changes or disappears).</summary>
    // Zdarzenie: zmiana.
    public event EventHandler? Changed;

    /// <summary>The message shown now, or null.</summary>
    // Bieżące.
    public Toast? Current { get; private set; }

    /// <summary>How many messages wait for their turn.</summary>
    // Liczba czekających.
    public int Waiting => _waiting.Count;

    /// <summary>Adds a message: shown at once when nothing is shown, otherwise it waits.</summary>
    // Dodaje powiadomienie.
    public void Add(Toast toast)
    {
        // Powiadomienie nie może być null.
        ArgumentNullException.ThrowIfNull(toast);
        // Brak bieżącego…
        if (Current is null)
        {
            // …pokazujemy…
            Show(toast);
            // …koniec.
            return;
        }

        // To samo…
        if (Current == toast)
        {
            // …od nowa czas…
            _shownMs = 0;
            // …koniec.
            return;
        }

        // Już czeka…
        if (_waiting.Contains(toast))
        {
            // …koniec.
            return;
        }

        // Do kolejki.
        _waiting.Enqueue(toast);
        // Za dużo…
        while (_waiting.Count > MaxWaiting)
        {
            // …usuwamy najstarsze.
            _ = _waiting.Dequeue();
        }
    }

    /// <summary>Lets <paramref name="elapsed"/> pass: the message ends when its time is over.</summary>
    // Upływ czasu.
    public void Advance(TimeSpan elapsed)
    {
        // Brak bieżącego…
        if (Current is null)
        {
            // …koniec.
            return;
        }

        // Dodajemy czas.
        _shownMs += elapsed.TotalMilliseconds;
        // Minął…
        if (_shownMs >= Current.DurationMs)
        {
            // …zamykamy.
            Dismiss();
        }
    }

    /// <summary>Ends the message shown now and shows the next one.</summary>
    // Zamyka bieżące.
    public void Dismiss()
    {
        // Brak…
        if (Current is null)
        {
            // …koniec.
            return;
        }

        // Są czekające…
        if (_waiting.Count > 0)
        {
            // …następne…
            Show(_waiting.Dequeue());
            // …koniec.
            return;
        }

        // Brak.
        Current = null;
        // Zerujemy czas.
        _shownMs = 0;
        // Zdarzenie.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Runs the action of the message shown and ends it; false when there is no such action.</summary>
    // Wykonuje akcję; zwraca, czy była.
    public bool Invoke()
    {
        // Brak akcji…
        if (Current is not { ActionText: not null, Action: { } action })
        {
            // …fałsz.
            return false;
        }

        // Zamykamy.
        Dismiss();
        // Akcja.
        action();
        // Sukces.
        return true;
    }

    // Pokazuje powiadomienie.
    private void Show(Toast toast)
    {
        // Bieżące.
        Current = toast;
        // Zerujemy czas.
        _shownMs = 0;
        // Zdarzenie.
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
