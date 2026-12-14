namespace BlokLab.WinForms.Help;

/// <summary>Remembers that the welcome slides were shown, so that they appear only at the first start (a marker file in AppData).</summary>
public sealed class WelcomeStore(string path)
{
    /// <summary>The marker file.</summary>
    public string Path { get; } = !string.IsNullOrWhiteSpace(path) ? path : throw new ArgumentException("A file is needed.", nameof(path));

    /// <summary>The store of the current Windows user: <c>%AppData%\BlokLab\powitanie.txt</c>.</summary>
    public static WelcomeStore ForCurrentUser() => new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BlokLab", "powitanie.txt"));

    /// <summary>True until the slides have been shown once.</summary>
    public bool ShouldShow => !File.Exists(Path);

    /// <summary>Notes that the slides were shown (also when the user skipped them); false when the marker cannot be written.</summary>
    public bool MarkShown()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
            File.WriteAllText(Path, DateTime.Now.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
