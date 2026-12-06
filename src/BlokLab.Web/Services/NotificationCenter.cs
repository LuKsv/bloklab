namespace BlokLab.Web.Services;

/// <summary>Publishes transient messages for the application notification component.</summary>
public sealed class NotificationCenter : IDisposable
{
    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(5);
    private CancellationTokenSource? _dismissCancellation;
    private long _nextId;

    /// <summary>Raised when the visible notification changes.</summary>
    public event EventHandler? Changed;

    /// <summary>The currently visible notification, if any.</summary>
    public NotificationMessage? Current { get; private set; }

    /// <summary>Shows a success message that disappears automatically.</summary>
    public void ShowSuccess(string text, TimeSpan? duration = null) => Show(NotificationKind.Success, text, duration);

    /// <summary>Shows an informational message that disappears automatically.</summary>
    public void ShowInformation(string text, TimeSpan? duration = null) => Show(NotificationKind.Information, text, duration);

    /// <summary>Shows an error message that disappears automatically.</summary>
    public void ShowError(string text, TimeSpan? duration = null) => Show(NotificationKind.Error, text, duration);

    /// <summary>Dismisses the current notification when its id matches.</summary>
    public void Dismiss(long id)
    {
        if (Current?.Id != id)
        {
            return;
        }

        CancelDismissal();
        Current = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose() => CancelDismissal();

    private void Show(NotificationKind kind, string text, TimeSpan? duration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        TimeSpan timeout = duration ?? DefaultDuration;
        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Powiadomienie musi być widoczne przez dodatni czas.");
        }

        CancelDismissal();
        NotificationMessage notification = new(++_nextId, kind, text);
        Current = notification;
        CancellationTokenSource cancellation = new();
        _dismissCancellation = cancellation;
        Changed?.Invoke(this, EventArgs.Empty);
        _ = DismissAfterAsync(notification.Id, timeout, cancellation.Token);
    }

    private async Task DismissAfterAsync(long id, TimeSpan duration, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(duration, cancellationToken);
            Dismiss(id);
        }
        catch (OperationCanceledException)
        {
            // A newer message or an explicit dismissal replaced this timer.
        }
    }

    private void CancelDismissal()
    {
        _dismissCancellation?.Cancel();
        _dismissCancellation?.Dispose();
        _dismissCancellation = null;
    }
}
