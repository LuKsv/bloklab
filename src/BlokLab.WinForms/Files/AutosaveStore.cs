using BlokLab.Engine.Diagrams;

namespace BlokLab.WinForms.Files;

/// <summary>The copy of the work in progress that waits for the next start (after a crash or a power cut).</summary>
public sealed class AutosaveStore(string path)
{
    /// <summary>The file with the copy.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\autozapis.json</c>.</summary>
    public static AutosaveStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "autozapis.json"));

    /// <summary>Saves the document; false when the file cannot be written.</summary>
    public bool Save(Document document) => DocumentFiles.Write(Path, document) is null;

    /// <summary>The saved copy, or null when there is none or it is damaged.</summary>
    public Document? Load() => File.Exists(Path) ? DocumentFiles.Read(Path).Document : null;

    /// <summary>Throws the copy away (the work was saved or given up on purpose).</summary>
    public void Clear()
    {
        try
        {
            File.Delete(Path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A copy that stays is only restored once more.
        }
    }
}
