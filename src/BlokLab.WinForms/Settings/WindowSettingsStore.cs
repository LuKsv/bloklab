using System.Text.Json;

namespace BlokLab.WinForms.Settings;

/// <summary>Keeps <see cref="WindowSettings"/> in a JSON file; a missing or damaged file simply means defaults.</summary>
public sealed class WindowSettingsStore(string path)
{
    /// <summary>The file with the settings.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A settings file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\okno.json</c>.</summary>
    public static WindowSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "okno.json"));

    /// <summary>The saved settings, or null when there are none or the file cannot be read.</summary>
    public WindowSettings? Load()
    {
        try
        {
            return File.Exists(Path) ? JsonSerializer.Deserialize(File.ReadAllText(Path), WindowSettingsJson.Default.WindowSettings) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Saves <paramref name="settings"/>; false when the file cannot be written (the window then just forgets).</summary>
    public bool Save(WindowSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(settings, WindowSettingsJson.Default.WindowSettings));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
