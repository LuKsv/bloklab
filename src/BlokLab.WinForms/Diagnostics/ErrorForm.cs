// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The „Coś poszło nie tak” window (UX-010): what happened in plain Polish, where the description was saved,
/// and the choice to go on or to close the program. Built in the Visual Studio form designer (<c>ErrorForm.Designer.cs</c>).
/// </summary>
// Okno błędu programu; klasa częściowa, dziedziczy po Form.
public partial class ErrorForm : Form
{
    // Folder dziennika (albo brak).
    private readonly string? _logFolder;

    /// <summary>A window for <paramref name="error"/>; <paramref name="logFile"/> is where the description was saved (null when it could not be).</summary>
    // Konstruktor.
    public ErrorForm(Exception error, string? logFile, ThemePalette? palette = null)
    {
        // Błąd nie może być null.
        ArgumentNullException.ThrowIfNull(error);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Opis błędu po polsku.
        messageLabel.Text = ErrorMessages.Describe(error);
        // Informacja o dzienniku.
        logLabel.Text = ErrorMessages.About(logFile);
        // Folder dziennika.
        _logFolder = logFile is null ? null : Path.GetDirectoryName(logFile);
        // Przycisk folderu.
        openFolderButton.Enabled = _logFolder is not null;
        // Motyw.
        Theme.Apply(this, palette ?? (Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light));
    }

    /// <summary>The text that says what happened.</summary>
    // Opis.
    public string Message => messageLabel.Text;

    /// <summary>The text that says where the description was saved.</summary>
    // Informacja o dzienniku.
    public string LogText => logLabel.Text;

    /// <summary>The „Otwórz folder dziennika” button.</summary>
    // Przycisk folderu.
    internal Button OpenFolderButton => openFolderButton;

    /// <summary>What the user chose; closing the window with the cross counts as <see cref="ErrorChoice.Exit"/>.</summary>
    // Wybór użytkownika.
    public ErrorChoice Choice => DialogResult == DialogResult.Retry ? ErrorChoice.Continue : ErrorChoice.Exit;

    // Klik „Otwórz folder”.
    private void openFolderButton_Click(object? sender, EventArgs e)
    {
        // Folder istnieje…
        if (_logFolder is not null && Directory.Exists(_logFolder))
        {
            // …otwieramy w Eksploratorze.
            _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(_logFolder) { UseShellExecute = true });
        }
    }
}
