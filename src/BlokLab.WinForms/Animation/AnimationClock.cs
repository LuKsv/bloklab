// Biblioteka pomiaru czasu.
using System.Diagnostics;

// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>Drives an <see cref="Animator"/> from a timer of the user interface thread (about 60 frames a second); it runs only while something animates.</summary>
// Zegar animacji (około 60 klatek na sekundę); realizuje IDisposable.
public sealed class AnimationClock : IDisposable
{
    // Animacje.
    private readonly Animator _animator;
    // Zegar okna.
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    // Stoper.
    private readonly Stopwatch _watch = new();
    // Ostatni odczyt.
    private TimeSpan _last;

    /// <summary>A clock for <paramref name="animator"/>.</summary>
    // Konstruktor.
    public AnimationClock(Animator animator)
    {
        // Animacje nie mogą być null.
        ArgumentNullException.ThrowIfNull(animator);
        // Animacje.
        _animator = animator;
        // Takt zegara: klatka.
        _timer.Tick += (_, _) => Tick();
    }

    /// <summary>Starts the timer (call it after starting animations; it stops by itself when they end).</summary>
    // Uruchamia zegar.
    public void Run()
    {
        // Nie działa…
        if (!_timer.Enabled)
        {
            // …od zera…
            _last = TimeSpan.Zero;
            // …stoper…
            _watch.Restart();
            // …start.
            _timer.Start();
        }
    }

    /// <summary>Whether the timer runs.</summary>
    // Czy działa.
    public bool IsRunning => _timer.Enabled;

    /// <summary>One step of the timer: advances the animator by the time since the last step.</summary>
    // Jedna klatka.
    public void Tick()
    {
        // Teraz.
        TimeSpan now = _watch.Elapsed;
        // Przesuwamy animacje.
        _animator.Advance(now - _last);
        // Zapamiętujemy.
        _last = now;
        // Koniec animacji…
        if (!_animator.IsBusy)
        {
            // …stop.
            _timer.Stop();
        }
    }

    /// <inheritdoc/>
    // Zwalnia zegar.
    public void Dispose() => _timer.Dispose();
}
