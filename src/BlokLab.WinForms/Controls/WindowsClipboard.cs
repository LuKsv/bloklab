// Biblioteka z wyjątkiem schowka.
using System.Runtime.InteropServices;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>Copies text to the Windows clipboard and reads it back.</summary>
// Schowek Windows (klasa statyczna); błąd schowka nie wywraca programu.
internal static class WindowsClipboard
{
    /// <summary>Copies <paramref name="text"/>; false when the clipboard is busy (another program holds it), instead of failing.</summary>
    // Zapisuje tekst.
    public static bool SetText(string text)
    {
        // Próbujemy…
        try
        {
            // …zapisać…
            Clipboard.SetText(text);
            // …sukces.
            return true;
        }
        // Schowek zajęty…
        catch (ExternalException)
        {
            // …porażka.
            return false;
        }
    }

    /// <summary>Copies <paramref name="data"/> in all its formats at once; false when the clipboard is busy, instead of failing.</summary>
    // Zapisuje dane w kilku formatach.
    public static bool SetData(IDataObject data)
    {
        // Próbujemy…
        try
        {
            // …zapisać (zostają po zamknięciu programu)…
            Clipboard.SetDataObject(data, copy: true);
            // …sukces.
            return true;
        }
        // Schowek zajęty…
        catch (ExternalException)
        {
            // …porażka.
            return false;
        }
    }

    /// <summary>The text on the clipboard, or null when there is none or another program holds the clipboard.</summary>
    // Odczytuje tekst.
    public static string? GetText()
    {
        // Próbujemy…
        try
        {
            // …tekst albo null.
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        // Schowek zajęty…
        catch (ExternalException)
        {
            // …null.
            return null;
        }
    }

    /// <summary>A copy of the picture on the clipboard, or null when there is none or another program holds the clipboard.</summary>
    // Odczytuje obraz.
    public static Bitmap? GetImage()
    {
        // Próbujemy…
        try
        {
            // …kopia obrazu albo null.
            return Clipboard.ContainsImage() && Clipboard.GetImage() is { } image ? new Bitmap(image) : null;
        }
        // Schowek zajęty…
        catch (ExternalException)
        {
            // …null.
            return null;
        }
    }
}
