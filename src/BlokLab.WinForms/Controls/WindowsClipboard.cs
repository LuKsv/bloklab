using System.Runtime.InteropServices;

namespace BlokLab.WinForms.Controls;

/// <summary>Copies text to the Windows clipboard and reads it back.</summary>
internal static class WindowsClipboard
{
    /// <summary>Copies <paramref name="text"/>; false when the clipboard is busy (another program holds it), instead of failing.</summary>
    public static bool SetText(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    /// <summary>The text on the clipboard, or null when there is none or another program holds the clipboard.</summary>
    public static string? GetText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    /// <summary>A copy of the picture on the clipboard, or null when there is none or another program holds the clipboard.</summary>
    public static Bitmap? GetImage()
    {
        try
        {
            return Clipboard.ContainsImage() && Clipboard.GetImage() is { } image ? new Bitmap(image) : null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }
}
