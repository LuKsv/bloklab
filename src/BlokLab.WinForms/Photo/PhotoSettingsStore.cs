// Biblioteki: szyfrowanie, kodowanie tekstu, JSON.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>
/// The consent and the API key in <c>%AppData%\BlokLab\foto.json</c>. The key is encrypted with the Windows data protection of the
/// current user (DPAPI), so the file is useless on another account or computer and the key is never in plain text on disk.
/// </summary>
// Magazyn ustawień zdjęcia w pliku (klucz zaszyfrowany dla użytkownika).
public sealed class PhotoSettingsStore(string path)
{
    /// <summary>The file of the store.</summary>
    // Ścieżka pliku (nie może być pusta).
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user.</summary>
    // Magazyn w folderze użytkownika.
    public static PhotoSettingsStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "foto.json"));

    /// <summary>The saved settings; the defaults (no consent, no key) when the file is missing or damaged.</summary>
    // Wczytuje ustawienia.
    public PhotoSettings Load()
    {
        // Próbujemy…
        try
        {
            // …brak pliku…
            if (!File.Exists(Path))
            {
                // …domyślne.
                return new PhotoSettings(false, null);
            }

            // Odczyt JSON.
            StoredSettings? stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(Path, Encoding.UTF8));
            // Pusty…
            if (stored is null)
            {
                // …domyślne.
                return new PhotoSettings(false, null);
            }

            // Klucz odszyfrowany (albo brak).
            string? key = stored.ProtectedKey is { Length: > 0 } text
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser))
                : null;
            // Ustawienia.
            return new PhotoSettings(stored.ConsentGiven, key);
        }
        // Błąd odczytu albo szyfru…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException or CryptographicException)
        {
            // …domyślne.
            return new PhotoSettings(false, null);
        }
    }

    /// <summary>Saves the settings; false when the file cannot be written.</summary>
    // Zapisuje ustawienia; zwraca, czy się udało.
    public bool Save(PhotoSettings settings)
    {
        // Ustawienia nie mogą być null.
        ArgumentNullException.ThrowIfNull(settings);
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            // …klucz zaszyfrowany (albo brak)…
            string? protectedKey = string.IsNullOrWhiteSpace(settings.ApiKey)
                ? null
                : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(settings.ApiKey.Trim()), null, DataProtectionScope.CurrentUser));
            // …zapis JSON…
            File.WriteAllText(Path, JsonSerializer.Serialize(new StoredSettings { ConsentGiven = settings.ConsentGiven, ProtectedKey = protectedKey }), Encoding.UTF8);
            // …sukces.
            return true;
        }
        // Błąd zapisu…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException)
        {
            // …porażka.
            return false;
        }
    }

    // Zapisywana postać ustawień.
    private sealed class StoredSettings
    {
        // Zgoda.
        public bool ConsentGiven { get; set; }

        // Zaszyfrowany klucz.
        public string? ProtectedKey { get; set; }
    }
}
