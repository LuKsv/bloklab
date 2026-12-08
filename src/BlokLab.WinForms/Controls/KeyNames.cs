namespace BlokLab.WinForms.Controls;

/// <summary>
/// Names of Windows keys as the website's keyboard events give them (<c>KeyboardEvent.key</c>), so that
/// <see cref="BlokLab.Editing.ShortcutRegistry"/> matches the same shortcuts in both versions.
/// </summary>
public static class KeyNames
{
    /// <summary>The name of <paramref name="key"/> (letters in lower case, <c>Enter</c>, <c>ArrowLeft</c>, …), or null for a key without one.</summary>
    public static string? Of(Keys key, bool shift = false) => (key & Keys.KeyCode) switch
    {
        >= Keys.A and <= Keys.Z and Keys code => ((char)('a' + (code - Keys.A))).ToString(),
        >= Keys.D0 and <= Keys.D9 and Keys digit => ((char)('0' + (digit - Keys.D0))).ToString(),
        >= Keys.NumPad0 and <= Keys.NumPad9 and Keys pad => ((char)('0' + (pad - Keys.NumPad0))).ToString(),
        Keys.Enter => "Enter",
        Keys.Escape => "Escape",
        Keys.Tab => "Tab",
        Keys.Delete => "Delete",
        Keys.Back => "Backspace",
        Keys.Space => " ",
        Keys.Left => "ArrowLeft",
        Keys.Right => "ArrowRight",
        Keys.Up => "ArrowUp",
        Keys.Down => "ArrowDown",
        Keys.Oemplus or Keys.Add => "+",
        Keys.OemMinus or Keys.Subtract => "-",
        Keys.OemQuestion => shift ? "?" : "/",
        Keys.F10 => "F10",
        Keys.Apps => "ContextMenu",
        _ => null,
    };
}
