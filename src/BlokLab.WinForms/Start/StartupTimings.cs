using System.Globalization;
using System.Text;

namespace BlokLab.WinForms.Start;

/// <summary>
/// The times of the stages of the start (UX-009): formatted as a short report, kept in a file in <c>%AppData%\BlokLab</c>,
/// only on this computer (nothing is sent anywhere). The goal: the main window is ready less than two seconds after the splash screen.
/// </summary>
public sealed class StartupTimings(string path)
{
    /// <summary>The goal: the main window is ready within this time after the splash screen appeared.</summary>
    public static readonly TimeSpan Goal = TimeSpan.FromSeconds(2);

    /// <summary>The file with the last report.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The file of the current Windows user: <c>%AppData%\BlokLab\czas-startu.txt</c>.</summary>
    public static StartupTimings ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "czas-startu.txt"));

    /// <summary>The report: one line per stage (name, a tab, milliseconds), the main window, the total and the verdict against <see cref="Goal"/>.</summary>
    /// <param name="stages">The stages of <see cref="StartupLoader"/>.</param>
    /// <param name="mainWindow">How long it took to build the main window.</param>
    /// <param name="when">When the start was measured.</param>
    public static string Format(IReadOnlyList<StartupStageResult> stages, TimeSpan mainWindow, DateTime when)
    {
        ArgumentNullException.ThrowIfNull(stages);
        var text = new StringBuilder();
        text.AppendLine(Ui.StartupReportTitle);
        text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{Ui.StartupReportDate}\t{when:yyyy-MM-dd HH:mm:ss}"));
        TimeSpan total = mainWindow;
        foreach (StartupStageResult stage in stages)
        {
            text.AppendLine(Line(stage.Name + (stage.Failed ? Ui.StartupReportFailed : string.Empty), stage.Elapsed));
            total += stage.Elapsed;
        }

        text.AppendLine(Line(Ui.StartupReportMainWindow, mainWindow));
        text.AppendLine(Line(Ui.StartupReportTotal, total));
        text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{Ui.StartupReportGoal}\t{(total < Goal ? Ui.StartupReportMet : Ui.StartupReportMissed)}"));
        return text.ToString();
    }

    /// <summary>Writes <paramref name="report"/> to <see cref="Path"/>; false when the file cannot be written (the start never fails because of it).</summary>
    public bool Save(string report)
    {
        ArgumentNullException.ThrowIfNull(report);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            File.WriteAllText(Path, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>The last saved report, or null when there is none.</summary>
    public string? Load()
    {
        try
        {
            return File.Exists(Path) ? File.ReadAllText(Path) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Line(string name, TimeSpan time) =>
        string.Create(CultureInfo.InvariantCulture, $"{name}\t{(int)Math.Round(time.TotalMilliseconds)} ms");
}
