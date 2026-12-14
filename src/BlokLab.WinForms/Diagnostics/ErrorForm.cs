using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The „Coś poszło nie tak” window (UX-010): what happened in plain Polish, where the description was saved,
/// and the choice to go on or to close the program. Built in the Visual Studio form designer (<c>ErrorForm.Designer.cs</c>).
/// </summary>
public partial class ErrorForm : Form
{
    private readonly string? _logFolder;

    /// <summary>A window for <paramref name="error"/>; <paramref name="logFile"/> is where the description was saved (null when it could not be).</summary>
    public ErrorForm(Exception error, string? logFile, ThemePalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(error);
        InitializeComponent();
        Icon = AppIcon.Load();
        messageLabel.Text = ErrorMessages.Describe(error);
        logLabel.Text = ErrorMessages.About(logFile);
        _logFolder = logFile is null ? null : Path.GetDirectoryName(logFile);
        openFolderButton.Enabled = _logFolder is not null;
        Theme.Apply(this, palette ?? (Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light));
    }

    /// <summary>The text that says what happened.</summary>
    public string Message => messageLabel.Text;

    /// <summary>The text that says where the description was saved.</summary>
    public string LogText => logLabel.Text;

    /// <summary>The „Otwórz folder dziennika” button.</summary>
    internal Button OpenFolderButton => openFolderButton;

    /// <summary>What the user chose; closing the window with the cross counts as <see cref="ErrorChoice.Exit"/>.</summary>
    public ErrorChoice Choice => DialogResult == DialogResult.Retry ? ErrorChoice.Continue : ErrorChoice.Exit;

    private void openFolderButton_Click(object? sender, EventArgs e)
    {
        if (_logFolder is not null && Directory.Exists(_logFolder))
        {
            _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(_logFolder) { UseShellExecute = true });
        }
    }
}
