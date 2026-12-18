using System.Text.Json;

namespace BlokLab.WinForms.Settings;

/// <summary>Keeps <see cref="LaplaceWindowSettings"/> in a JSON file; a missing or damaged file simply means defaults.</summary>
public sealed class LaplaceWindowSettingsStore(string path)
{
    /// <summary>The file with the settings.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A settings file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\laplace.json</c>.</summary>
    public static LaplaceWindowSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "laplace.json"));

    /// <summary>The saved settings, or null when there are none or the file cannot be read.</summary>
    public LaplaceWindowSettings? Load()
    {
        try
        {
            return File.Exists(Path) ? JsonSerializer.Deserialize(File.ReadAllText(Path), LaplaceWindowSettingsJson.Default.LaplaceWindowSettings) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Saves <paramref name="settings"/>; false when the file cannot be written (the window then just forgets).</summary>
    public bool Save(LaplaceWindowSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(settings, LaplaceWindowSettingsJson.Default.LaplaceWindowSettings));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
