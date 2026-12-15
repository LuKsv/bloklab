using System.Text;

namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The error log (UX-010): one text file per day in <c>%AppData%\BlokLab\dziennik</c>, only on this computer.
/// An entry has the time, the version, the kind and the message of the error and its stack. The folder of the user's profile
/// is replaced by <c>%USERPROFILE%</c>, so the file holds no user name.
/// </summary>
public sealed class ErrorLog(string folder)
{
    /// <summary>The folder of the log files.</summary>
    public string Folder { get; } = !string.IsNullOrWhiteSpace(folder) ? folder : throw new ArgumentException("A folder is needed.", nameof(folder));

    /// <summary>The log of the current Windows user: <c>%AppData%\BlokLab\dziennik</c>.</summary>
    public static ErrorLog ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "dziennik"));

    /// <summary>The file of <paramref name="day"/>: <c>yyyy-MM-dd.txt</c>.</summary>
    public string FileOf(DateTime day) => Path.Combine(Folder, day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".txt");

    /// <summary>Appends an entry for <paramref name="error"/>; returns the file, or null when it cannot be written (reporting an error never fails).</summary>
    public string? Write(Exception error, DateTime? when = null)
    {
        ArgumentNullException.ThrowIfNull(error);
        DateTime now = when ?? DateTime.Now;
        try
        {
            Directory.CreateDirectory(Folder);
            string file = FileOf(now);
            File.AppendAllText(file, Entry(error, now), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return file;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The text of one entry (the profile folder hidden).</summary>
    public static string Entry(Exception error, DateTime when)
    {
        ArgumentNullException.ThrowIfNull(error);
        var text = new StringBuilder();
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"=== {when:yyyy-MM-dd HH:mm:ss} · BlokLab {Start.SplashForm.VersionText()} ==="));
        text.AppendLine(error.ToString());
        text.AppendLine();
        return Hide(text.ToString());
    }

    /// <summary>The text with the profile folder and the user name replaced by placeholders.</summary>
    public static string Hide(string text)
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string result = string.IsNullOrEmpty(profile) ? text : text.Replace(profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        return string.IsNullOrEmpty(Environment.UserName) ? result : result.Replace(Environment.UserName, "%USER%", StringComparison.OrdinalIgnoreCase);
    }
}
