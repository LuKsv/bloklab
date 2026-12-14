namespace BlokLab.WinForms.Toasts;

/// <summary>
/// The line of messages (UX-023): one is shown at a time, the next appears when it ends. The time comes from outside
/// (<see cref="Advance"/>), so the order and the lengths are exact in tests. A message equal to the one shown only
/// restarts its time, so a repeated „Zapisano” does not pile up.
/// </summary>
public sealed class ToastQueue
{
    /// <summary>How long a message stays by default, in milliseconds.</summary>
    public const int DefaultDurationMs = 3500;

    /// <summary>The most messages kept waiting; the oldest waiting ones are dropped beyond it.</summary>
    public const int MaxWaiting = 5;

    private readonly Queue<Toast> _waiting = new();
    private double _shownMs;

    /// <summary>Raised when the message shown changes (appears, changes or disappears).</summary>
    public event EventHandler? Changed;

    /// <summary>The message shown now, or null.</summary>
    public Toast? Current { get; private set; }

    /// <summary>How many messages wait for their turn.</summary>
    public int Waiting => _waiting.Count;

    /// <summary>Adds a message: shown at once when nothing is shown, otherwise it waits.</summary>
    public void Add(Toast toast)
    {
        ArgumentNullException.ThrowIfNull(toast);
        if (Current is null)
        {
            Show(toast);
            return;
        }

        if (Current == toast)
        {
            _shownMs = 0;
            return;
        }

        if (_waiting.Contains(toast))
        {
            return;
        }

        _waiting.Enqueue(toast);
        while (_waiting.Count > MaxWaiting)
        {
            _ = _waiting.Dequeue();
        }
    }

    /// <summary>Lets <paramref name="elapsed"/> pass: the message ends when its time is over.</summary>
    public void Advance(TimeSpan elapsed)
    {
        if (Current is null)
        {
            return;
        }

        _shownMs += elapsed.TotalMilliseconds;
        if (_shownMs >= Current.DurationMs)
        {
            Dismiss();
        }
    }

    /// <summary>Ends the message shown now and shows the next one.</summary>
    public void Dismiss()
    {
        if (Current is null)
        {
            return;
        }

        if (_waiting.Count > 0)
        {
            Show(_waiting.Dequeue());
            return;
        }

        Current = null;
        _shownMs = 0;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Runs the action of the message shown and ends it; false when there is no such action.</summary>
    public bool Invoke()
    {
        if (Current is not { ActionText: not null, Action: { } action })
        {
            return false;
        }

        Dismiss();
        action();
        return true;
    }

    private void Show(Toast toast)
    {
        Current = toast;
        _shownMs = 0;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
