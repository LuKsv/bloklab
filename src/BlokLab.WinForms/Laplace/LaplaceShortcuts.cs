// Przestrzeń nazw edycji.
using BlokLab.Editing;

// Przestrzeń nazw okna Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The keys of the section „Transformata Laplace’a” for the window „Skróty klawiszowe”: writing formulas in the equation
/// field (<c>/</c>, <c>^</c>, arrows, selection, clipboard), the fields of the conditions and the menu of the window.
/// The fields handle these keys themselves, so they are described, not dispatched.
/// </summary>
// Skróty klawiszowe okna Laplace’a (klasa statyczna).
public static class LaplaceShortcuts
{
    /// <summary>A new registry with every key of the section.</summary>
    // Tworzy rejestr skrótów.
    public static ShortcutRegistry Create()
    {
        // Nowy rejestr.
        var shortcuts = new ShortcutRegistry();
        // Skróty: id, klawisze, opis, grupa.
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
            ("laplace-plot", "F4", Ui.SolutionPlotTitle, ShortcutGroup.Solving),
            ("laplace-classical", "Shift+F5", Ui.LaplaceSolveClassical, ShortcutGroup.Solving),
            ("laplace-paste-set", "Ctrl+Shift+V", Ui.LaplacePasteSet, ShortcutGroup.Solving),
            ("laplace-new", "Ctrl+N", Ui.LaplaceMenuNew.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-open", "Ctrl+O", Ui.LaplaceMenuOpen.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-save", "Ctrl+S", Ui.LaplaceMenuSave.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-copy-solution", "Ctrl+Shift+C", Ui.LaplaceMenuCopySolution.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-copy-latex", "Ctrl+Shift+L", Ui.LaplaceMenuCopyLatex.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-copy-plot", "Ctrl+Shift+G", Ui.LaplaceMenuCopyPlot.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-print", "Ctrl+P", Ui.MenuPrint, ShortcutGroup.Editing),
            ("laplace-photo", "Ctrl+Shift+O", Ui.LaplacePhotoMenu.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-save-as", "Ctrl+Shift+S", Ui.LaplaceMenuSaveAs.Replace("&", "", StringComparison.Ordinal), ShortcutGroup.Editing),
            ("laplace-help", "F1", Ui.LaplaceMenuShortcuts, ShortcutGroup.Help),
            ("laplace-table", "F2", Ui.LaplaceMenuTable, ShortcutGroup.Help),
            ("laplace-theory", "F3", Ui.TheoryTitle, ShortcutGroup.Help),
        ];
        // Dla każdego skrótu…
        foreach ((string id, string keys, string description, ShortcutGroup group) in lines)
        {
            // …dodajemy opis.
            shortcuts.Describe(id, keys, description, group);
        }

        // Rejestr.
        return shortcuts;
    }
}
