namespace BlokLab.WinForms.Animation;

/// <summary>
/// Runs animations: every call of <see cref="Advance"/> gives each running animation its next frame with the eased progress
/// (0 to 1). The time comes from outside (<see cref="AnimationClock"/> in the program, the test in tests), so the order and
/// the number of frames are exact. With animations switched off an animation ends at once with the final frame.
/// </summary>
public sealed class Animator
{
    private readonly Func<bool> _enabled;
    private readonly List<AnimationHandle> _running = [];

    /// <summary>An animator that animates only while <paramref name="enabled"/> returns true.</summary>
    public Animator(Func<bool> enabled)
    {
        ArgumentNullException.ThrowIfNull(enabled);
        _enabled = enabled;
    }

    /// <summary>The animator of the program: follows <see cref="AnimationPolicy.Enabled"/>.</summary>
    public static Animator Shared { get; } = new(() => AnimationPolicy.Enabled);

    /// <summary>Whether some animation still runs.</summary>
    public bool IsBusy => _running.Any(handle => handle.IsRunning);

    /// <summary>Starts an animation of <paramref name="durationMs"/> milliseconds.</summary>
    /// <param name="durationMs">Length in milliseconds; not more than 0 means "at once".</param>
    /// <param name="easing">The curve.</param>
    /// <param name="frame">Called with the eased progress, ending with exactly 1.</param>
    /// <param name="completed">Called once after the last frame (not after a cancel).</param>
    public AnimationHandle Start(double durationMs, Easing easing, Action<double> frame, Action? completed = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var handle = new AnimationHandle(durationMs, easing, frame, completed);
        if (durationMs <= 0 || !_enabled())
        {
            handle.IsRunning = false;
            frame(1);
            completed?.Invoke();
            return handle;
        }

        frame(0);
        _running.Add(handle);
        return handle;
    }

    /// <summary>Moves every running animation forward by <paramref name="elapsed"/> and gives it its frame.</summary>
    public void Advance(TimeSpan elapsed)
    {
        foreach (AnimationHandle handle in _running.ToArray())
        {
            if (!handle.IsRunning)
            {
                continue;
            }

            handle.ElapsedMs += elapsed.TotalMilliseconds;
            if (handle.ElapsedMs >= handle.DurationMs)
            {
                handle.IsRunning = false;
                handle.Frame(1);
                handle.Completed?.Invoke();
            }
            else
            {
                handle.Frame(EasingCurves.Apply(handle.Easing, handle.ElapsedMs / handle.DurationMs));
            }
        }

        _running.RemoveAll(handle => !handle.IsRunning);
    }

    /// <summary>Stops every running animation without frames or callbacks.</summary>
    public void CancelAll()
    {
        foreach (AnimationHandle handle in _running)
        {
            handle.Cancel();
        }

        _running.Clear();
    }
}
