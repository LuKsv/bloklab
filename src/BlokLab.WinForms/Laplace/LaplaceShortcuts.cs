using BlokLab.Editing;

namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The keys of the section „Transformata Laplace’a” for the window „Skróty klawiszowe”: writing formulas in the equation
/// field (<c>/</c>, <c>^</c>, arrows, selection, clipboard), the fields of the conditions and the menu of the window.
/// The fields handle these keys themselves, so they are described, not dispatched.
/// </summary>
public static class LaplaceShortcuts
{
    /// <summary>A new registry with every key of the section.</summary>
    public static ShortcutRegistry Create()
    {
        var shortcuts = new ShortcutRegistry();
        (string Id, string Keys, string Description, ShortcutGroup Group)[] lines =
        [
            ("laplace-fraction", "/", Ui.LaplaceKeyFraction, ShortcutGroup.Elements),
            ("laplace-power", "^", Ui.LaplaceKeyPower, ShortcutGroup.Elements),
            ("laplace-parenthesis", "(", Ui.LaplaceKeyParenthesis, ShortcutGroup.Elements),
            ("laplace-greek", Ui.LaplaceKeysGreek, Ui.LaplaceKeyGreek, ShortcutGroup.Elements),
            ("laplace-move", "← → ↑ ↓, Home, End", Ui.LaplaceKeyMove, ShortcutGroup.Editing),
            ("laplace-select", Ui.LaplaceKeysSelect, Ui.LaplaceKeySelect, ShortcutGroup.Editing),
            ("laplace-word", "Ctrl+← →, Ctrl+Backspace, Ctrl+Delete", Ui.LaplaceKeyWord, ShortcutGroup.Editing),
            ("laplace-split", "Backspace", Ui.LaplaceKeySplit, ShortcutGroup.Editing),
            ("laplace-clipboard", "Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+A", Ui.LaplaceKeyClipboard, ShortcutGroup.Editing),
            ("laplace-undo", "Ctrl+Z", Ui.ShortcutUndo, ShortcutGroup.Editing),
            ("laplace-redo", "Ctrl+Y / Ctrl+Shift+Z", Ui.ShortcutRedo, ShortcutGroup.Editing),
            ("laplace-next-field", "Tab", Ui.LaplaceKeyNextField, ShortcutGroup.Editing),
            ("laplace-back", "Esc", Ui.LaplaceKeyBack, ShortcutGroup.Editing),
            ("laplace-scroll", Ui.LaplaceKeysScroll, Ui.LaplaceKeyScroll, ShortcutGroup.View),
            ("laplace-solve", "Enter / F5", Ui.LaplaceSolve, ShortcutGroup.Solving),
            ("laplace-help", "F1", Ui.LaplaceMenuShortcuts, ShortcutGroup.Help),
        ];
        foreach ((string id, string keys, string description, ShortcutGroup group) in lines)
        {
            shortcuts.Describe(id, keys, description, group);
        }

        return shortcuts;
    }
}
