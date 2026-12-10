namespace BlokLab.WinForms.Files;

/// <summary>The files opened or saved last (newest first, at most <see cref="Capacity"/>), kept one path per line in a text file.</summary>
public sealed class RecentFilesStore
{
    /// <summary>How many paths are remembered.</summary>
    public const int Capacity = 8;

    private readonly string _path;
    private readonly List<string> _items = [];

    /// <summary>A store in <paramref name="path"/>; a missing or unreadable file means an empty list.</summary>
    public RecentFilesStore(string path)
    {
        _path = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));
        try
        {
            if (File.Exists(_path))
            {
                _items.AddRange(File.ReadAllLines(_path).Where(line => !string.IsNullOrWhiteSpace(line)).Take(Capacity));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _items.Clear();
        }
    }

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\ostatnie.txt</c>.</summary>
    public static RecentFilesStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "ostatnie.txt"));

    /// <summary>The remembered paths, newest first.</summary>
    public IReadOnlyList<string> Items => _items;

    /// <summary>Puts <paramref name="path"/> at the top (once) and saves the list.</summary>
    public void Add(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string full = Path.GetFullPath(path);
        _items.RemoveAll(item => string.Equals(item, full, StringComparison.OrdinalIgnoreCase));
        _items.Insert(0, full);
        if (_items.Count > Capacity)
        {
            _items.RemoveRange(Capacity, _items.Count - Capacity);
        }

        Save();
    }

    /// <summary>Forgets <paramref name="path"/> (a file that no longer opens) and saves the list.</summary>
    public void Remove(string path)
    {
        if (_items.RemoveAll(item => string.Equals(item, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Save();
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllLines(_path, _items);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The list is only a convenience; the window just forgets it.
        }
    }
}
