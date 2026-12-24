// Biblioteki: kultura, kodowanie tekstu.
using System.Globalization;
using System.Text;

// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>
/// The times of the stages of the start (UX-009): formatted as a short report, kept in a file in <c>%AppData%\BlokLab</c>,
/// only on this computer (nothing is sent anywhere). The goal: the main window is ready less than two seconds after the splash screen.
/// </summary>
// Zapis czasów startu do pliku.
public sealed class StartupTimings(string path)
{
    /// <summary>The goal: the main window is ready within this time after the splash screen appeared.</summary>
    // Cel: 2 s.
    public static readonly TimeSpan Goal = TimeSpan.FromSeconds(2);

    /// <summary>The file with the last report.</summary>
    // Ścieżka pliku (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The file of the current Windows user: <c>%AppData%\BlokLab\czas-startu.txt</c>.</summary>
    // Plik w folderze użytkownika.
    public static StartupTimings ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "czas-startu.txt"));

    /// <summary>The report: one line per stage (name, a tab, milliseconds), the main window, the total and the verdict against <see cref="Goal"/>.</summary>
    /// <param name="stages">The stages of <see cref="StartupLoader"/>.</param>
    /// <param name="mainWindow">How long it took to build the main window.</param>
    /// <param name="when">When the start was measured.</param>
    // Raport czasów.
    public static string Format(IReadOnlyList<StartupStageResult> stages, TimeSpan mainWindow, DateTime when)
    {
        // Etapy nie mogą być null.
        ArgumentNullException.ThrowIfNull(stages);
        // Tekst.
        var text = new StringBuilder();
        // Tytuł.
        text.AppendLine(Ui.StartupReportTitle);
        // Data.
        text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{Ui.StartupReportDate}\t{when:yyyy-MM-dd HH:mm:ss}"));
        // Suma.
        TimeSpan total = mainWindow;
        // Dla każdego etapu…
        foreach (StartupStageResult stage in stages)
        {
            // …linia…
            text.AppendLine(Line(stage.Name + (stage.Failed ? Ui.StartupReportFailed : string.Empty), stage.Elapsed));
            // …suma.
            total += stage.Elapsed;
        }

        // Okno główne.
        text.AppendLine(Line(Ui.StartupReportMainWindow, mainWindow));
        // Razem.
        text.AppendLine(Line(Ui.StartupReportTotal, total));
        // Cel osiągnięty albo nie.
        text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{Ui.StartupReportGoal}\t{(total < Goal ? Ui.StartupReportMet : Ui.StartupReportMissed)}"));
        // Tekst.
        return text.ToString();
    }

    /// <summary>Writes <paramref name="report"/> to <see cref="Path"/>; false when the file cannot be written (the start never fails because of it).</summary>
    // Zapisuje raport; zwraca, czy się udało.
    public bool Save(string report)
    {
        // Raport nie może być null.
        ArgumentNullException.ThrowIfNull(report);
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            // …zapis…
            File.WriteAllText(Path, report, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            // …sukces.
            return true;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // …porażka.
            return false;
        }
    }

    /// <summary>The last saved report, or null when there is none.</summary>
    // Wczytuje raport (albo null).
    public string? Load()
    {
        // Próbujemy…
        try
        {
            // …czytamy.
            return File.Exists(Path) ? File.ReadAllText(Path) : null;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …null.
            return null;
        }
    }

    // Linia raportu.
    private static string Line(string name, TimeSpan time) =>
        string.Create(CultureInfo.InvariantCulture, $"{name}\t{(int)Math.Round(time.TotalMilliseconds)} ms");
}
