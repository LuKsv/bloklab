using System.Diagnostics;

namespace BlokLab.WinForms.Animation;

/// <summary>Drives an <see cref="Animator"/> from a timer of the user interface thread (about 60 frames a second); it runs only while something animates.</summary>
public sealed class AnimationClock : IDisposable
{
    private readonly Animator _animator;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private readonly Stopwatch _watch = new();
    private TimeSpan _last;

    /// <summary>A clock for <paramref name="animator"/>.</summary>
    public AnimationClock(Animator animator)
    {
        ArgumentNullException.ThrowIfNull(animator);
        _animator = animator;
        _timer.Tick += (_, _) => Tick();
    }

    /// <summary>Starts the timer (call it after starting animations; it stops by itself when they end).</summary>
    public void Run()
    {
        if (!_timer.Enabled)
        {
            _last = TimeSpan.Zero;
            _watch.Restart();
            _timer.Start();
        }
    }

    /// <summary>Whether the timer runs.</summary>
    public bool IsRunning => _timer.Enabled;

    /// <summary>One step of the timer: advances the animator by the time since the last step.</summary>
    public void Tick()
    {
        TimeSpan now = _watch.Elapsed;
        _animator.Advance(now - _last);
        _last = now;
        if (!_animator.IsBusy)
        {
            _timer.Stop();
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _timer.Dispose();
}
