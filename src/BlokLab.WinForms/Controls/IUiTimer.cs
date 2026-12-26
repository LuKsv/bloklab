// Przestrzeń nazw kontrolek programu.
namespace BlokLab.WinForms.Controls;

/// <summary>A timer of the window thread (a Windows Forms timer in the program, a manual one in the tests).</summary>
// Zegar wątku okna: interfejs, żeby testy mogły go podmienić.
public interface IUiTimer : IDisposable
{
    /// <summary>The time between the start and the tick, in milliseconds.</summary>
    // Odstęp w milisekundach.
    int Interval { get; set; }

    /// <summary>True between <see cref="Start"/> and <see cref="Stop"/>.</summary>
    // Czy zegar chodzi.
    bool Enabled { get; }

    /// <summary>Raised when the interval has passed.</summary>
    // Zdarzenie: minął odstęp.
    event EventHandler? Tick;

    /// <summary>Starts counting the interval from now.</summary>
    // Start odliczania.
    void Start();

    /// <summary>Stops counting.</summary>
    // Zatrzymanie.
    void Stop();
}
