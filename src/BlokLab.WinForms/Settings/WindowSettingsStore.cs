// Biblioteka JSON.
using System.Text.Json;

// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>Keeps <see cref="WindowSettings"/> in a JSON file; a missing or damaged file simply means defaults.</summary>
// Magazyn ustawień okna schematów.
public sealed class WindowSettingsStore(string path)
{
    /// <summary>The file with the settings.</summary>
    // Ścieżka (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A settings file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\okno.json</c>.</summary>
    // Plik w folderze użytkownika.
    public static WindowSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "okno.json"));

    /// <summary>The saved settings, or null when there are none or the file cannot be read.</summary>
    // Wczytuje (albo null).
    public WindowSettings? Load()
    {
        // Próbujemy…
        try
        {
            // …czytamy.
            return File.Exists(Path) ? JsonSerializer.Deserialize(File.ReadAllText(Path), WindowSettingsJson.Default.WindowSettings) : null;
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
    public bool Save(WindowSettings settings)
    {
        // Ustawienia nie mogą być null.
        ArgumentNullException.ThrowIfNull(settings);
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            // …zapis…
            File.WriteAllText(Path, JsonSerializer.Serialize(settings, WindowSettingsJson.Default.WindowSettings));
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
