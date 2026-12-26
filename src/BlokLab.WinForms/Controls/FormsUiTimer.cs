// Przestrzeń nazw kontrolek programu.
namespace BlokLab.WinForms.Controls;

/// <summary>The <see cref="IUiTimer"/> of the program: a <see cref="System.Windows.Forms.Timer"/>.</summary>
// Zegar okna na podstawie zegara Windows Forms.
public sealed class FormsUiTimer : IUiTimer
{
    // Zegar Windows Forms.
    private readonly System.Windows.Forms.Timer _timer = new();

    /// <inheritdoc/>
    // Odstęp zegara.
    public int Interval
    {
        // Odczyt.
        get => _timer.Interval;
        // Zapis.
        set => _timer.Interval = value;
    }

    /// <inheritdoc/>
    // Czy chodzi.
    public bool Enabled => _timer.Enabled;

    /// <inheritdoc/>
    // Zdarzenie przekazane z zegara.
    public event EventHandler? Tick
    {
        // Dodanie obsługi.
        add => _timer.Tick += value;
        // Usunięcie obsługi.
        remove => _timer.Tick -= value;
    }

    /// <inheritdoc/>
    // Start.
    public void Start() => _timer.Start();

    /// <inheritdoc/>
    // Zatrzymanie.
    public void Stop() => _timer.Stop();

    /// <inheritdoc/>
    // Zwolnienie zegara.
    public void Dispose() => _timer.Dispose();
}
