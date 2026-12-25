// Przestrzeń nazw schematów.
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>The copy of the work in progress that waits for the next start (after a crash or a power cut).</summary>
// Autozapis schematu.
public sealed class AutosaveStore(string path)
{
    /// <summary>The file with the copy.</summary>
    // Ścieżka (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\autozapis.json</c>.</summary>
    // Plik w folderze użytkownika.
    public static AutosaveStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "autozapis.json"));

    /// <summary>Saves the document; false when the file cannot be written.</summary>
    // Zapisuje; zwraca, czy się udało.
    public bool Save(Document document) => DocumentFiles.Write(Path, document) is null;

    /// <summary>The saved copy, or null when there is none or it is damaged.</summary>
    // Wczytuje (albo null).
    public Document? Load() => File.Exists(Path) ? DocumentFiles.Read(Path).Document : null;

    /// <summary>Throws the copy away (the work was saved or given up on purpose).</summary>
    // Usuwa autozapis.
    public void Clear()
    {
        // Próbujemy…
        try
        {
            // …usunąć.
            File.Delete(Path);
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A copy that stays is only restored once more.
        }
    }
}
