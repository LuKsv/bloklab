// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>One running animation: lets the caller stop it.</summary>
// Uchwyt jednej animacji (można ją przerwać).
public sealed class AnimationHandle
{
    // Konstruktor (tylko z Animator).
    internal AnimationHandle(double durationMs, Easing easing, Action<double> frame, Action? completed)
    {
        // Czas trwania.
        DurationMs = durationMs;
        // Krzywa.
        Easing = easing;
        // Klatka.
        Frame = frame;
        // Koniec.
        Completed = completed;
    }

    /// <summary>Whether the animation still runs (false after it ended or was cancelled).</summary>
    // Czy trwa.
    public bool IsRunning { get; internal set; } = true;

    // Czas trwania.
    internal double DurationMs { get; }

    // Krzywa.
    internal Easing Easing { get; }

    // Funkcja klatki.
    internal Action<double> Frame { get; }

    // Funkcja końca.
    internal Action? Completed { get; }

    // Upływ czasu.
    internal double ElapsedMs { get; set; }

    /// <summary>Stops the animation where it is: no more frames and no completion callback.</summary>
    // Przerywa.
    public void Cancel() => IsRunning = false;
}
