namespace BlokLab.WinForms.Start;

/// <summary>A shortcut under the cards of the start screen: a window that opens without entering the editor.</summary>
/// <param name="Id">A short stable id.</param>
/// <param name="Title">The Polish name on the button.</param>
/// <param name="Create">Makes the window in the colours of the start screen.</param>
public sealed record StartShortcut(string Id, string Title, Func<Theming.ThemePalette, Form> Create)
{
    /// <summary>The shortcuts of the program, in the order of the row.</summary>
    public static IReadOnlyList<StartShortcut> Default { get; } =
    [
        new("tasks", Ui.StartShortcutTasks, palette => new Pages.TasksForm(palette)),
        new("practice", Ui.StartShortcutPractice, palette => new Pages.PracticeForm(palette)),
        new("circuits", Ui.StartShortcutCircuits, palette => new Pages.CircuitsForm(palette)),
        new("photo", Ui.StartShortcutPhoto, palette => new Photo.PhotoForm(palette)),
    ];
}
