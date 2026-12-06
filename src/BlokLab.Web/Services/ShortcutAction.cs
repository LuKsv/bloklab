namespace BlokLab.Web.Services;

/// <summary>Shortcut metadata used for matching keys and displaying the help list.</summary>
/// <param name="Id">Stable action id.</param>
/// <param name="Key">Keyboard event key, such as <c>Z</c> or <c>Enter</c>.</param>
/// <param name="Description">Polish description shown in shortcut help.</param>
/// <param name="RequiresControlOrMeta">Whether Ctrl on Windows/Linux or Command on macOS is required.</param>
/// <param name="RequiresShift">Whether Shift is required.</param>
public sealed record ShortcutAction(
    string Id,
    string Key,
    string Description,
    bool RequiresControlOrMeta,
    bool RequiresShift);
