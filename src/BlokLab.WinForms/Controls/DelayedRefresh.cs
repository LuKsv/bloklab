// Przestrzeń nazw kontrolek programu.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A refresh that waits for a pause (LDZ-004): every <see cref="Request"/> starts the wait again, and the action runs once, when
/// the given time has passed since the last request; <see cref="RunNow"/> and <see cref="Flush"/> do not wait.
/// </summary>
// Odświeżenie po przerwie w pisaniu.
public sealed class DelayedRefresh : IDisposable
{
    // Akcja odświeżenia.
    private readonly Action _refresh;

    // Zegar.
    private readonly IUiTimer _timer;

    /// <summary>A refresh by <paramref name="refresh"/> after <paramref name="milliseconds"/> of quiet, counted by <paramref name="timer"/>.</summary>
    // Konstruktor.
    public DelayedRefresh(int milliseconds, Action refresh, IUiTimer timer)
    {
        // Czas dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(milliseconds);
        // Akcja musi być podana.
        ArgumentNullException.ThrowIfNull(refresh);
        // Zegar musi być podany.
        ArgumentNullException.ThrowIfNull(timer);
        // Akcja.
        _refresh = refresh;
        // Zegar.
        _timer = timer;
        // Odstęp.
        _timer.Interval = milliseconds;
        // Po odstępie: odświeżenie.
        _timer.Tick += (_, _) => RunNow();
    }

    /// <summary>True while a requested refresh waits.</summary>
    // Czy czeka odświeżenie.
    public bool Pending => _timer.Enabled;

    /// <summary>Asks for a refresh after the pause; an earlier request waits again from now.</summary>
    // Prośba o odświeżenie po przerwie.
    public void Request()
    {
        // Odliczanie od nowa.
        _timer.Stop();
        // Start.
        _timer.Start();
    }

    /// <summary>Refreshes at once (a waiting request is dropped).</summary>
    // Odświeżenie od razu.
    public void RunNow()
    {
        // Bez czekania.
        _timer.Stop();
        // Odświeżenie.
        _refresh();
    }

    /// <summary>Refreshes at once only when a request waits (before solving, so the result follows the last keys).</summary>
    // Odświeżenie, jeśli czeka.
    public void Flush()
    {
        // Czeka…
        if (Pending)
        {
            // …od razu.
            RunNow();
        }
    }

    /// <summary>Stops and frees the timer.</summary>
    // Zwolnienie zegara.
    public void Dispose()
    {
        // Zatrzymanie.
        _timer.Stop();
        // Zwolnienie.
        _timer.Dispose();
    }
}
