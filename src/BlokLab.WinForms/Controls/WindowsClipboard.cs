using System.Runtime.InteropServices;

namespace BlokLab.WinForms.Controls;

/// <summary>Copies text to the Windows clipboard.</summary>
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
}
