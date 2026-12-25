// Biblioteka JSON.
using System.Text.Json;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>Keeps <see cref="LaplaceWindowSettings"/> in a JSON file; a missing or damaged file simply means defaults.</summary>
// Magazyn ustawień okna Laplace’a.
public sealed class LaplaceWindowSettingsStore(string path)
{
    /// <summary>The file with the settings.</summary>
    // Ścieżka (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A settings file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\laplace.json</c>.</summary>
    // Plik w folderze użytkownika.
    public static LaplaceWindowSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "laplace.json"));

    /// <summary>The saved settings, or null when there are none or the file cannot be read.</summary>
    // Wczytuje (albo null).
    public LaplaceWindowSettings? Load()
    {
        // Próbujemy…
        try
        {
            // …czytamy.
            return File.Exists(Path) ? JsonSerializer.Deserialize(File.ReadAllText(Path), LaplaceWindowSettingsJson.Default.LaplaceWindowSettings) : null;
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            // …null.
            return null;
        }
    }

    /// <summary>Saves <paramref name="settings"/>; false when the file cannot be written (the window then just forgets).</summary>
    // Zapisuje; zwraca, czy się udało.
    public bool Save(LaplaceWindowSettings settings)
    {
        // Ustawienia nie mogą być null.
        ArgumentNullException.ThrowIfNull(settings);
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            // …zapis…
            File.WriteAllText(Path, JsonSerializer.Serialize(settings, LaplaceWindowSettingsJson.Default.LaplaceWindowSettings));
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
