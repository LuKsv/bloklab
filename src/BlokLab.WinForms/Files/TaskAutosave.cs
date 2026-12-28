// Atrybuty sprawdzania null.
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>
/// The copy of unsaved tasks of the window „Transformata Laplace’a” (LDZ-017), written every 30 s while there are changes
/// and offered back at the next start when the program did not close properly (a crash or a power cut).
/// </summary>
// Kopia niezapisanych zadań.
public sealed class TaskAutosave(string folder)
{
    /// <summary>The name of the file with the copy.</summary>
    // Nazwa pliku kopii.
    public const string FileName = "kopia-zadan.zad";

    /// <summary>The file with the copy.</summary>
    // Ścieżka kopii (folder nie może być pusty).
    public string Path { get; } = System.IO.Path.Combine(!string.IsNullOrWhiteSpace(folder) ? folder : throw new ArgumentException("A folder is needed.", nameof(folder)), FileName);

    /// <summary>The copy of the current Windows user: <c>%AppData%\BlokLab\kopia-zadan.zad</c>.</summary>
    // Kopia w folderze użytkownika.
    public static TaskAutosave ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab"));

    /// <summary>Writes <paramref name="text"/> (a <c>.zad</c> text); false when the file cannot be written.</summary>
    // Zapisuje kopię; zwraca, czy się udało.
    public bool Save(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            // …zapis.
            File.WriteAllText(Path, text);
            // Sukces.
            return true;
        }
        // Błąd zapisu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …porażka.
            return false;
        }
    }

    /// <summary>The text of the copy; false when there is none or it cannot be read.</summary>
    // Czyta kopię.
    public bool TryLoad([NotNullWhen(true)] out string? text)
    {
        // Próbujemy…
        try
        {
            // …kopia jest: tekst, inaczej null.
            text = File.Exists(Path) ? File.ReadAllText(Path) : null;
        }
        // Błąd odczytu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …brak.
            text = null;
        }

        // Czy jest kopia.
        return text is not null;
    }

    /// <summary>Throws the copy away (the tasks were saved, given up on purpose, or the window closed properly).</summary>
    // Usuwa kopię.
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
            // …kopia zostaje (nic złego).
        }
    }
}
