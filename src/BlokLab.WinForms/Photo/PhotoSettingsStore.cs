using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BlokLab.WinForms.Photo;

/// <summary>
/// The consent and the API key in <c>%AppData%\BlokLab\foto.json</c>. The key is encrypted with the Windows data protection of the
/// current user (DPAPI), so the file is useless on another account or computer and the key is never in plain text on disk.
/// </summary>
public sealed class PhotoSettingsStore(string path)
{
    /// <summary>The file of the store.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user.</summary>
    public static PhotoSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "foto.json"));

    /// <summary>The saved settings; the defaults (no consent, no key) when the file is missing or damaged.</summary>
    public PhotoSettings Load()
    {
        try
        {
            if (!File.Exists(Path))
            {
                return new PhotoSettings(false, null);
            }

            StoredSettings? stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(Path, Encoding.UTF8));
            if (stored is null)
            {
                return new PhotoSettings(false, null);
            }

            string? key = stored.ProtectedKey is { Length: > 0 } text
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser))
                : null;
            return new PhotoSettings(stored.ConsentGiven, key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException or CryptographicException)
        {
            return new PhotoSettings(false, null);
        }
    }

    /// <summary>Saves the settings; false when the file cannot be written.</summary>
    public bool Save(PhotoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            string? protectedKey = string.IsNullOrWhiteSpace(settings.ApiKey)
                ? null
                : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(settings.ApiKey.Trim()), null, DataProtectionScope.CurrentUser));
            File.WriteAllText(Path, JsonSerializer.Serialize(new StoredSettings { ConsentGiven = settings.ConsentGiven, ProtectedKey = protectedKey }), Encoding.UTF8);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return false;
        }
    }

    private sealed class StoredSettings
    {
        public bool ConsentGiven { get; set; }

        public string? ProtectedKey { get; set; }
    }
}
