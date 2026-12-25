// Przestrzeń nazw plików.
namespace BlokLab.WinForms.Files;

/// <summary>The files opened or saved last (newest first, at most <see cref="Capacity"/>), kept one path per line in a text file.</summary>
// Lista ostatnich plików.
public sealed class RecentFilesStore
{
    /// <summary>How many paths are remembered.</summary>
    // Najwięcej pozycji.
    public const int Capacity = 8;

    // Ścieżka.
    private readonly string _path;
    // Pozycje.
    private readonly List<string> _items = [];

    /// <summary>A store in <paramref name="path"/>; a missing or unreadable file means an empty list.</summary>
    // Konstruktor (wczytuje listę).
    public RecentFilesStore(string path)
    {
        // Ścieżka (nie może być pusta).
        _path = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));
        // Próbujemy…
        try
        {
            // …plik istnieje…
            if (File.Exists(_path))
            {
                // …wczytujemy.
                _items.AddRange(File.ReadAllLines(_path).Where(line => !string.IsNullOrWhiteSpace(line)).Take(Capacity));
            }
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // …pusta lista.
            _items.Clear();
        }
    }

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\ostatnie.txt</c>.</summary>
    // Plik w folderze użytkownika.
    public static RecentFilesStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "ostatnie.txt"));

    /// <summary>The remembered paths, newest first.</summary>
    // Pozycje.
    public IReadOnlyList<string> Items => _items;

    /// <summary>Puts <paramref name="path"/> at the top (once) and saves the list.</summary>
    // Dodaje plik na początek.
    public void Add(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Pełna ścieżka.
        string full = Path.GetFullPath(path);
        // Bez powtórzeń.
        _items.RemoveAll(item => string.Equals(item, full, StringComparison.OrdinalIgnoreCase));
        // Na początek.
        _items.Insert(0, full);
        // Za dużo…
        if (_items.Count > Capacity)
        {
            // …usuwamy najstarsze.
            _items.RemoveRange(Capacity, _items.Count - Capacity);
        }

        // Zapis.
        Save();
    }

    /// <summary>Forgets <paramref name="path"/> (a file that no longer opens) and saves the list.</summary>
    // Usuwa plik z listy.
    public void Remove(string path)
    {
        // Usunięto…
        if (_items.RemoveAll(item => string.Equals(item, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)) > 0)
        {
            // …zapis.
            Save();
        }
    }

    // Zapisuje listę.
    private void Save()
    {
        // Próbujemy…
        try
        {
            // …folder…
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            // …zapis.
            File.WriteAllLines(_path, _items);
        }
        // Błąd…
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The list is only a convenience; the window just forgets it.
        }
    }
}
