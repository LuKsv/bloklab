namespace BlokLab.WinForms.Animation;

/// <summary>One running animation: lets the caller stop it.</summary>
public sealed class AnimationHandle
{
    internal AnimationHandle(double durationMs, Easing easing, Action<double> frame, Action? completed)
    {
        DurationMs = durationMs;
        Easing = easing;
        Frame = frame;
        Completed = completed;
    }

    /// <summary>Whether the animation still runs (false after it ended or was cancelled).</summary>
    public bool IsRunning { get; internal set; } = true;

    internal double DurationMs { get; }

    internal Easing Easing { get; }

    internal Action<double> Frame { get; }

    internal Action? Completed { get; }

    internal double ElapsedMs { get; set; }

    /// <summary>Stops the animation where it is: no more frames and no completion callback.</summary>
    public void Cancel() => IsRunning = false;
}
