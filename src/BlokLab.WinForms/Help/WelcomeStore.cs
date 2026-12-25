// Przestrzeń nazw pomocy.
namespace BlokLab.WinForms.Help;

/// <summary>Remembers that the welcome slides were shown, so that they appear only at the first start (a marker file in AppData).</summary>
// Zapamiętuje, że powitanie było pokazane.
public sealed class WelcomeStore(string path)
{
    /// <summary>The marker file.</summary>
    // Ścieżka (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\powitanie.txt</c>.</summary>
    // Plik w folderze użytkownika.
    public static WelcomeStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "powitanie.txt"));

    /// <summary>True until the slides have been shown once.</summary>
    // Czy pokazać.
    public bool ShouldShow => !File.Exists(Path);

    /// <summary>Notes that the slides were shown (also when the user skipped them); false when the marker cannot be written.</summary>
    // Zapisuje, że pokazano.
    public bool MarkShown()
    {
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            // …zapis…
            File.WriteAllText(Path, DateTime.Now.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
            // …sukces.
            return true;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …porażka.
            return false;
        }
    }
}
