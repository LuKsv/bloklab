using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The menu of the window „Transformata Laplace’a”: the order, the keys, and every item works or is hidden.</summary>
public class LaplaceMenuTests
{
    private static ToolStripMenuItem Menu(LaplaceForm form, string text) =>
        form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == text);

    private static string[] Shown(ToolStripMenuItem menu) =>
        [.. menu.DropDownItems.Cast<ToolStripItem>().Where(item => item.Available).Select(item => item is ToolStripSeparator ? "—" : item.Text!)];

    [Fact]
    public void TheMenus_HaveTheirItemsInOrder()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.Equal([Ui.MenuFile, Ui.MenuEdit, Ui.MenuView, Ui.LaplaceMenuExamples, Ui.LaplaceMenuTask, Ui.MenuHelpWindows], form.MainMenuStrip!.Items.Cast<ToolStripItem>().Select(item => item.Text));
        Assert.Equal([Ui.LaplaceMenuNew, Ui.LaplaceMenuOpen, Ui.LaplaceMenuSave, Ui.LaplaceMenuSaveAs, Ui.MenuRecent, Ui.LaplacePhotoMenu, "—", Ui.MenuSavePdf, Ui.LaplaceMenuSavePdfResults, Ui.MenuPrint, Ui.MenuPrintPreview, Ui.LaplaceMenuCopyResult, "—", Ui.MenuSettings, Ui.MenuChangeSection, Ui.MenuExit], Shown(Menu(form, Ui.MenuFile)));
        Assert.Equal([Ui.ShortcutUndo, Ui.ShortcutRedo, "—", Ui.EquationMenuCut, Ui.ShortcutCopy, Ui.ShortcutPaste, Ui.EquationMenuSelectAll, "—", Ui.LaplaceMenuCopySolution, Ui.LaplaceMenuCopyLatex, Ui.LaplaceMenuCopyPlot], Shown(Menu(form, Ui.MenuEdit)));
        Assert.Equal([Ui.LaplaceSolve, Ui.LaplaceSolveClassical, Ui.SolutionPlotTitle, Ui.LaplacePasteSet, Ui.LaplaceMenuClear, "—", Ui.LaplaceMenuPractice], Shown(Menu(form, Ui.LaplaceMenuTask)));
        Assert.Equal([Ui.LaplaceMenuShortcuts, Ui.LaplaceMenuNotation, Ui.LaplaceMenuTable, Ui.TheoryTitle, Ui.MenuReportProblem, "—", Ui.LaplaceMenuAbout, Ui.MenuAbout], Shown(Menu(form, Ui.MenuHelpWindows)));
    }

    [Fact]
    public void ThePdfAndThePrint_AreShown()
    {
        using LaplaceForm form = new(Theme.Light);
        ToolStripItem[] file = [.. Menu(form, Ui.MenuFile).DropDownItems.Cast<ToolStripItem>()];

        Assert.True(file.Single(item => item.Text == Ui.MenuSavePdf).Available);
        Assert.True(file.Single(item => item.Text == Ui.LaplaceMenuSavePdfResults).Available);
        Assert.True(file.Single(item => item.Text == Ui.MenuPrint).Available);
        Assert.True(file.Single(item => item.Text == Ui.MenuPrintPreview).Available);
    }

    [Fact]
    public void TheKeys_AreShownAtTheItems()
    {
        using LaplaceForm form = new(Theme.Light);
        ToolStripMenuItem solve = Menu(form, Ui.LaplaceMenuTask).DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.LaplaceSolve);
        ToolStripMenuItem shortcuts = Menu(form, Ui.MenuHelpWindows).DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.LaplaceMenuShortcuts);

        Assert.Equal(Keys.F5, solve.ShortcutKeys);
        Assert.Contains("Enter", solve.ShortcutKeyDisplayString, StringComparison.Ordinal);
        Assert.Equal(Keys.F1, shortcuts.ShortcutKeys);
        Assert.All(Menu(form, Ui.MenuEdit).DropDownItems.OfType<ToolStripMenuItem>(), item => Assert.False(string.IsNullOrEmpty(item.ShortcutKeyDisplayString) && item.ShortcutKeys == Keys.None, item.Text));
    }

    [Fact]
    public void CopyResult_CopiesTheResult_AfterSolving()
    {
        using LaplaceForm form = new(Theme.Light);
        string? copied = null;
        form.CopyToClipboard = text =>
        {
            copied = text;
            return true;
        };
        ToolStripMenuItem copyResult = Menu(form, Ui.MenuFile).DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.LaplaceMenuCopyResult);

        copyResult.PerformClick();
        Assert.Null(copied);

        form.EquationText = "x' + x = 0, x(0) = 1";
        Assert.True(form.Solve(), form.Problem);
        copyResult.PerformClick();

        Assert.Equal("x(t) = e^(-t)", copied);
    }

    [Fact]
    public void TheEditItems_WorkOnTheEquation()
    {
        using LaplaceForm form = new(Theme.Light);
        string? clipboard = null;
        form.EquationBox.CopyToClipboard = text =>
        {
            clipboard = text;
            return true;
        };
        form.EquationBox.ReadClipboard = () => clipboard;
        form.EquationText = "x' + x = 1";
        ToolStripMenuItem[] edit = [.. Menu(form, Ui.MenuEdit).DropDownItems.OfType<ToolStripMenuItem>()];

        edit.Single(item => item.Text == Ui.EquationMenuSelectAll).PerformClick();
        edit.Single(item => item.Text == Ui.EquationMenuCut).PerformClick();
        Assert.Equal("", form.EquationText);
        edit.Single(item => item.Text == Ui.ShortcutPaste).PerformClick();

        Assert.Equal("x' + x = 1", form.EquationText);
        Assert.Equal("x' + x = 1", clipboard);
    }

    [Fact]
    public void F1_OpensTheShortcuts_AndASecondF1ClosesThem()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        BlokLab.WinForms.Help.ShortcutHelpForm? window = form.ShowShortcutHelp();
        Assert.NotNull(window);
        Assert.Contains(form.Shortcuts.Help, line => line.Description == Ui.LaplaceSolve);

        Assert.Null(form.ShowShortcutHelp());
    }
}
