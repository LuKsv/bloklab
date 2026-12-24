// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// Names of Windows keys as the website's keyboard events give them (<c>KeyboardEvent.key</c>), so that
/// <see cref="BlokLab.Editing.ShortcutRegistry"/> matches the same shortcuts in both versions.
/// </summary>
// Nazwy klawiszy jak w przeglądarce (klasa statyczna).
public static class KeyNames
{
    /// <summary>The name of <paramref name="key"/> (letters in lower case, <c>Enter</c>, <c>ArrowLeft</c>, …), or null for a key without one.</summary>
    // Nazwa klawisza albo null.
    public static string? Of(Keys key, bool shift = false) => (key & Keys.KeyCode) switch
    {
        // Litery.
        >= Keys.A and <= Keys.Z and Keys code => ((char)('a' + (code - Keys.A))).ToString(),
        // Cyfry.
        >= Keys.D0 and <= Keys.D9 and Keys digit => ((char)('0' + (digit - Keys.D0))).ToString(),
        // Cyfry klawiatury numerycznej.
        >= Keys.NumPad0 and <= Keys.NumPad9 and Keys pad => ((char)('0' + (pad - Keys.NumPad0))).ToString(),
        // Enter.
        Keys.Enter => "Enter",
        // Esc.
        Keys.Escape => "Escape",
        // Tab.
        Keys.Tab => "Tab",
        // Delete.
        Keys.Delete => "Delete",
        // Backspace.
        Keys.Back => "Backspace",
        // Spacja.
        Keys.Space => " ",
        // W lewo.
        Keys.Left => "ArrowLeft",
        // W prawo.
        Keys.Right => "ArrowRight",
        // W górę.
        Keys.Up => "ArrowUp",
        // W dół.
        Keys.Down => "ArrowDown",
        // Plus.
        Keys.Oemplus or Keys.Add => "+",
        // Minus.
        Keys.OemMinus or Keys.Subtract => "-",
        // Ukośnik albo znak zapytania.
        Keys.OemQuestion => shift ? "?" : "/",
        // F10.
        Keys.F10 => "F10",
        // Klawisz menu.
        Keys.Apps => "ContextMenu",
        // Inne: brak.
        _ => null,
    };
}
