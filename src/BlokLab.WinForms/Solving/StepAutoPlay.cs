using BlokLab.Editing;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// Plays the steps of a <see cref="StepPlayback"/> one after another (UX-025). The time comes from outside (<see cref="Advance"/>),
/// so the tests are exact; the window feeds it from a timer. It stops by itself after the last step or when the player closes.
/// </summary>
public sealed class StepAutoPlay
{
    private readonly StepPlayback _playback;
    private double _waitedMs;

    /// <summary>An auto player of <paramref name="playback"/>, stopped, at normal speed.</summary>
    public StepAutoPlay(StepPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(playback);
        _playback = playback;
        _playback.Changed += (_, _) =>
        {
            if (!_playback.Active)
            {
                Stop();
            }
        };
    }

    /// <summary>Raised when playing starts or stops, or the speed changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether the steps are being played now.</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>The speed of playing.</summary>
    public StepAutoPlaySpeed Speed { get; private set; } = StepAutoPlaySpeed.Normal;

    /// <summary>How long one step stays, in milliseconds.</summary>
    public int IntervalMs => IntervalOf(Speed);

    /// <summary>How long a step stays at <paramref name="speed"/>, in milliseconds.</summary>
    public static int IntervalOf(StepAutoPlaySpeed speed) => speed switch
    {
        StepAutoPlaySpeed.Slow => 3000,
        StepAutoPlaySpeed.Fast => 1000,
        _ => 2000,
    };

    /// <summary>Starts playing; from the last step it goes back to the first one. False when no steps are open.</summary>
    public bool Start()
    {
        if (!_playback.Active)
        {
            return false;
        }

        if (!_playback.CanGoForward)
        {
            while (_playback.CanGoBack)
            {
                _playback.Previous();
            }
        }

        _waitedMs = 0;
        IsPlaying = true;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Stops playing.</summary>
    public void Stop()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Starts when stopped, stops when playing.</summary>
    public void Toggle()
    {
        if (IsPlaying)
        {
            Stop();
        }
        else
        {
            _ = Start();
        }
    }

    /// <summary>Changes the speed to the next one (slow, normal, fast, and round again).</summary>
    public void CycleSpeed() => SetSpeed((StepAutoPlaySpeed)(((int)Speed + 1) % Enum.GetValues<StepAutoPlaySpeed>().Length));

    /// <summary>Sets the speed.</summary>
    public void SetSpeed(StepAutoPlaySpeed speed)
    {
        Speed = speed;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lets <paramref name="elapsed"/> pass: goes to the next step when the time of the step is over; stops after the last one.</summary>
    public void Advance(TimeSpan elapsed)
    {
        if (!IsPlaying)
        {
            return;
        }

        _waitedMs += elapsed.TotalMilliseconds;
        if (_waitedMs < IntervalMs)
        {
            return;
        }

        _waitedMs = 0;
        if (_playback.CanGoForward)
        {
            _playback.Next();
        }

        if (!_playback.CanGoForward)
        {
            Stop();
        }
    }
}
