// Przestrzeń nazw edycji.
using BlokLab.Editing;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// Plays the steps of a <see cref="StepPlayback"/> one after another (UX-025). The time comes from outside (<see cref="Advance"/>),
/// so the tests are exact; the window feeds it from a timer. It stops by itself after the last step or when the player closes.
/// </summary>
// Automatyczne odtwarzanie kroków (logika bez interfejsu, łatwa do testów).
public sealed class StepAutoPlay
{
    // Odtwarzanie kroków.
    private readonly StepPlayback _playback;
    // Czas oczekiwania.
    private double _waitedMs;

    /// <summary>An auto player of <paramref name="playback"/>, stopped, at normal speed.</summary>
    // Konstruktor.
    public StepAutoPlay(StepPlayback playback)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(playback);
        // Zapamiętujemy.
        _playback = playback;
        // Zmiana odtwarzania…
        _playback.Changed += (_, _) =>
        {
            // …koniec odtwarzania…
            if (!_playback.Active)
            {
                // …zatrzymujemy.
                Stop();
            }
        };
    }

    /// <summary>Raised when playing starts or stops, or the speed changes.</summary>
    // Zdarzenie: zmiana stanu.
    public event EventHandler? Changed;

    /// <summary>Whether the steps are being played now.</summary>
    // Czy odtwarza.
    public bool IsPlaying { get; private set; }

    /// <summary>The speed of playing.</summary>
    // Prędkość.
    public StepAutoPlaySpeed Speed { get; private set; } = StepAutoPlaySpeed.Normal;

    /// <summary>How long one step stays, in milliseconds.</summary>
    // Odstęp między krokami.
    public int IntervalMs => IntervalOf(Speed);

    /// <summary>How long a step stays at <paramref name="speed"/>, in milliseconds.</summary>
    // Odstęp dla prędkości.
    public static int IntervalOf(StepAutoPlaySpeed speed) => speed switch
    {
        // Wolno: 3 s.
        StepAutoPlaySpeed.Slow => 3000,
        // Szybko: 1 s.
        StepAutoPlaySpeed.Fast => 1000,
        // Zwykle: 2 s.
        _ => 2000,
    };

    /// <summary>Starts playing; from the last step it goes back to the first one. False when no steps are open.</summary>
    // Zaczyna odtwarzanie.
    public bool Start()
    {
        // Brak odtwarzania…
        if (!_playback.Active)
        {
            // …fałsz.
            return false;
        }

        // Na końcu…
        if (!_playback.CanGoForward)
        {
            // …wracamy…
            while (_playback.CanGoBack)
            {
                // …na początek.
                _playback.Previous();
            }
        }

        // Od zera.
        _waitedMs = 0;
        // Odtwarza.
        IsPlaying = true;
        // Zdarzenie.
        Changed?.Invoke(this, EventArgs.Empty);
        // Sukces.
        return true;
    }

    /// <summary>Stops playing.</summary>
    // Zatrzymuje.
    public void Stop()
    {
        // Odtwarza…
        if (IsPlaying)
        {
            // …stop…
            IsPlaying = false;
            // …zdarzenie.
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Starts when stopped, stops when playing.</summary>
    // Przełącza.
    public void Toggle()
    {
        // Odtwarza…
        if (IsPlaying)
        {
            // …stop.
            Stop();
        }
        // Inaczej…
        else
        {
            // …start.
            _ = Start();
        }
    }

    /// <summary>Changes the speed to the next one (slow, normal, fast, and round again).</summary>
    // Następna prędkość (po kolei).
    public void CycleSpeed() => SetSpeed((StepAutoPlaySpeed)(((int)Speed + 1) % Enum.GetValues<StepAutoPlaySpeed>().Length));

    /// <summary>Sets the speed.</summary>
    // Ustawia prędkość.
    public void SetSpeed(StepAutoPlaySpeed speed)
    {
        // Zapamiętujemy.
        Speed = speed;
        // Zdarzenie.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lets <paramref name="elapsed"/> pass: goes to the next step when the time of the step is over; stops after the last one.</summary>
    // Upływ czasu.
    public void Advance(TimeSpan elapsed)
    {
        // Nie odtwarza…
        if (!IsPlaying)
        {
            // …nic.
            return;
        }

        // Dodajemy czas.
        _waitedMs += elapsed.TotalMilliseconds;
        // Za wcześnie…
        if (_waitedMs < IntervalMs)
        {
            // …nic.
            return;
        }

        // Od zera.
        _waitedMs = 0;
        // Jest następny…
        if (_playback.CanGoForward)
        {
            // …krok dalej.
            _playback.Next();
        }

        // Koniec…
        if (!_playback.CanGoForward)
        {
            // …stop.
            Stop();
        }
    }
}
