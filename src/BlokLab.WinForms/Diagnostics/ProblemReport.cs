// Biblioteka kodowania tekstu.
using System.Text;

// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The „Zgłoś problem” file (UX-047): the description written by the user, the version of the program and the error log,
/// ready to be sent. The folder of the user's profile and the user name never appear in it; the diagram is added only when
/// the user ticks it.
/// </summary>
// Zgłoszenie problemu do pliku (klasa statyczna).
public static class ProblemReport
{
    /// <summary>How many of the newest log files go into the report.</summary>
    // Liczba dołączonych plików dziennika.
    public const int LogFilesIncluded = 3;

    /// <summary>The text of the report.</summary>
    /// <param name="description">What the user says went wrong.</param>
    /// <param name="log">The log whose newest files are attached (null: none).</param>
    /// <param name="diagramScript">The diagram in BlokScript, or null when the user did not agree to attach it.</param>
    // Tekst zgłoszenia.
    public static string Build(string description, ErrorLog? log, string? diagramScript)
    {
        // Opis nie może być null.
        ArgumentNullException.ThrowIfNull(description);
        // Tekst.
        var text = new StringBuilder();
        // Nagłówek.
        text.AppendLine(Ui.ReportFileHeader);
        // Wersja.
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Wersja: {Start.SplashForm.VersionText()}"));
        // System.
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"System: {Environment.OSVersion.VersionString}"));
        // Pusta linia.
        text.AppendLine();
        // Nagłówek opisu.
        text.AppendLine("--- Opis ---");
        // Opis.
        text.AppendLine(description.Trim());
        // Pusta linia.
        text.AppendLine();
        // Nagłówek dziennika.
        text.AppendLine(Ui.ReportFileLogHeader);
        // Dziennik.
        string logText = ReadLog(log);
        // Dziennik albo „pusty”.
        text.AppendLine(logText.Length == 0 ? "(pusty)" : logText);
        // Jest schemat…
        if (diagramScript is not null)
        {
            // …pusta linia…
            text.AppendLine();
            // …nagłówek…
            text.AppendLine("--- Schemat (BlokScript) ---");
            // …schemat.
            text.AppendLine(diagramScript);
        }

        // Bez danych osobowych.
        return ErrorLog.Hide(text.ToString());
    }

    /// <summary>Writes the report to <paramref name="path"/> (UTF-8); false when the file cannot be written.</summary>
    // Zapisuje zgłoszenie; zwraca, czy się udało.
    public static bool Save(string path, string description, ErrorLog? log, string? diagramScript)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Próbujemy…
        try
        {
            // …zapis…
            File.WriteAllText(path, Build(description, log, diagramScript), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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

    // Czyta ostatnie pliki dziennika.
    private static string ReadLog(ErrorLog? log)
    {
        // Brak dziennika…
        if (log is null || !Directory.Exists(log.Folder))
        {
            // …pusty.
            return string.Empty;
        }

        // Próbujemy…
        try
        {
            // …najnowsze pliki…
            IEnumerable<string> files = Directory.GetFiles(log.Folder, "*.txt").OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal).Take(LogFilesIncluded).Reverse();
            // …tekst.
            return string.Join(Environment.NewLine, files.Select(File.ReadAllText)).TrimEnd();
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …pusty.
            return string.Empty;
        }
    }
}
