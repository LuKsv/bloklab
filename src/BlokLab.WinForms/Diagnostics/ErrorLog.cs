// Biblioteka kodowania tekstu.
using System.Text;

// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The error log (UX-010): one text file per day in <c>%AppData%\BlokLab\dziennik</c>, only on this computer.
/// An entry has the time, the version, the kind and the message of the error and its stack. The folder of the user's profile
/// is replaced by <c>%USERPROFILE%</c>, so the file holds no user name.
/// </summary>
// Dziennik błędów (jeden plik na dzień).
public sealed class ErrorLog(string folder)
{
    /// <summary>The folder of the log files.</summary>
    // Folder (nie może być pusty).
    public string Folder { get; } = !string.IsNullOrWhiteSpace(folder) ? folder : throw new ArgumentException("A folder is needed.", nameof(folder));

    /// <summary>The log of the current Windows user: <c>%AppData%\BlokLab\dziennik</c>.</summary>
    // Folder użytkownika.
    public static ErrorLog ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "dziennik"));

    /// <summary>The file of <paramref name="day"/>: <c>yyyy-MM-dd.txt</c>.</summary>
    // Plik dnia.
    public string FileOf(DateTime day) => Path.Combine(Folder, day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ".txt");

    /// <summary>Appends an entry for <paramref name="error"/>; returns the file, or null when it cannot be written (reporting an error never fails).</summary>
    // Zapisuje błąd; zwraca plik albo null.
    public string? Write(Exception error, DateTime? when = null)
    {
        // Błąd nie może być null.
        ArgumentNullException.ThrowIfNull(error);
        // Czas.
        DateTime now = when ?? DateTime.Now;
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(Folder);
            // …plik…
            string file = FileOf(now);
            // …dopisujemy…
            File.AppendAllText(file, Entry(error, now), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            // …plik.
            return file;
        }
        // Błąd zapisu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // …null.
            return null;
        }
    }

    /// <summary>The text of one entry (the profile folder hidden).</summary>
    // Wpis dziennika.
    public static string Entry(Exception error, DateTime when)
    {
        // Błąd nie może być null.
        ArgumentNullException.ThrowIfNull(error);
        // Tekst.
        var text = new StringBuilder();
        // Nagłówek z czasem.
        text.AppendLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"=== {when:yyyy-MM-dd HH:mm:ss} · BlokLab {Start.SplashForm.VersionText()} ==="));
        // Błąd.
        text.AppendLine(error.ToString());
        // Pusta linia.
        text.AppendLine();
        // Bez danych osobowych.
        return Hide(text.ToString());
    }

    /// <summary>The text with the profile folder and the user name replaced by placeholders.</summary>
    // Ukrywa nazwę użytkownika i folder profilu.
    public static string Hide(string text)
    {
        // Folder profilu.
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // Zastępujemy folder.
        string result = string.IsNullOrEmpty(profile) ? text : text.Replace(profile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        // Zastępujemy nazwę.
        return string.IsNullOrEmpty(Environment.UserName) ? result : result.Replace(Environment.UserName, "%USER%", StringComparison.OrdinalIgnoreCase);
    }
}
