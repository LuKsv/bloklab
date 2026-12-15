namespace BlokLab.WinForms.Photo;

/// <summary>Picks the photo from what the user dropped on a window.</summary>
public static class PhotoDrop
{
    /// <summary>The first dropped file, or null when the data holds no file.</summary>
    public static string? FirstFile(IDataObject? data) =>
        data?.GetDataPresent(DataFormats.FileDrop) == true && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files ? files[0] : null;
}
