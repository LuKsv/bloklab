using System.Text;

namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The „Zgłoś problem” file (UX-047): the description written by the user, the version of the program and the error log,
/// ready to be sent. The folder of the user's profile and the user name never appear in it; the diagram is added only when
/// the user ticks it.
/// </summary>
public static class ProblemReport
{
    /// <summary>How many of the newest log files go into the report.</summary>
    public const int LogFilesIncluded = 3;

    /// <summary>The text of the report.</summary>
    /// <param name="description">What the user says went wrong.</param>
    /// <param name="log">The log whose newest files are attached (null: none).</param>
    /// <param name="diagramScript">The diagram in BlokScript, or null when the user did not agree to attach it.</param>
    public static string Build(string description, ErrorLog? log, string? diagramScript)
    {
        ArgumentNullException.ThrowIfNull(description);
        var text = new StringBuilder();
        text.AppendLine("BlokLab: zgłoszenie problemu");
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Wersja: {Start.SplashForm.VersionText()}"));
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"System: {Environment.OSVersion.VersionString}"));
        text.AppendLine();
        text.AppendLine("--- Opis ---");
        text.AppendLine(description.Trim());
        text.AppendLine();
        text.AppendLine("--- Dziennik błędów ---");
        string logText = ReadLog(log);
        text.AppendLine(logText.Length == 0 ? "(pusty)" : logText);
        if (diagramScript is not null)
        {
            text.AppendLine();
            text.AppendLine("--- Schemat (BlokScript) ---");
            text.AppendLine(diagramScript);
        }

        return ErrorLog.Hide(text.ToString());
    }

    /// <summary>Writes the report to <paramref name="path"/> (UTF-8); false when the file cannot be written.</summary>
    public static bool Save(string path, string description, ErrorLog? log, string? diagramScript)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            File.WriteAllText(path, Build(description, log, diagramScript), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    private static string ReadLog(ErrorLog? log)
    {
        if (log is null || !Directory.Exists(log.Folder))
        {
            return string.Empty;
        }

        try
        {
            IEnumerable<string> files = Directory.GetFiles(log.Folder, "*.txt").OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal).Take(LogFilesIncluded).Reverse();
            return string.Join(Environment.NewLine, files.Select(File.ReadAllText)).TrimEnd();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}
