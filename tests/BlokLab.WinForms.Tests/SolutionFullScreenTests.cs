namespace BlokLab.WinForms.Tests;

/// <summary>The solution on the whole window, F11 (UX-027).</summary>
public class SolutionFullScreenTests
{
    [Fact]
    public void FullScreen_HidesThePaletteAndTheDrawing_AndComesBackWithTheSameSizes()
    {
        using var form = new MainForm(() => false);
        form.Show();
        int palette = form.PaletteWidth;
        int solution = form.SolutionWidth;

        form.SolutionFullScreen = true;
        Assert.True(form.Workspace.Panel1Collapsed);
        Assert.True(form.Body.Panel1Collapsed);
        Assert.False(form.SolutionCollapsed);

        form.SolutionFullScreen = false;
        Assert.False(form.Workspace.Panel1Collapsed);
        Assert.False(form.Body.Panel1Collapsed);
        Assert.Equal((palette, solution), (form.PaletteWidth, form.SolutionWidth));
    }

    [Fact]
    public void ItStartsFromAHiddenSolution_AndShowsIt()
    {
        using var form = new MainForm(() => false);
        form.SolutionCollapsed = true;
        form.SolutionFullScreen = true;
        Assert.False(form.SolutionCollapsed);
    }

    [Fact]
    public void TheMenuItem_HasF11_AndFollowsTheMode()
    {
        using var form = new MainForm(() => false);
        ToolStripMenuItem item = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
            .SelectMany(menu => menu.DropDownItems.OfType<ToolStripMenuItem>())
            .Single(candidate => candidate.Text == Ui.MenuSolutionFullScreen);
        Assert.Equal(Keys.F11, item.ShortcutKeys);

        item.PerformClick();
        Assert.True(form.SolutionFullScreen);
        Assert.True(item.Checked);
        item.PerformClick();
        Assert.False(form.SolutionFullScreen);
        Assert.False(item.Checked);
    }

    [Fact]
    public void TheNotice_SaysHowToGoBack()
    {
        using var form = new MainForm(() => false);
        form.SolutionFullScreen = true;
        Assert.Equal(Ui.SolutionFullScreenOn, form.LastNotice);
        form.SolutionFullScreen = false;
        Assert.Equal(Ui.SolutionFullScreenOff, form.LastNotice);
    }

    [Fact]
    public void TheSavedSizes_SurviveAFullScreenSession()
    {
        using var form = new MainForm(() => false);
        form.Show();
        var before = form.CurrentSettings();
        form.SolutionFullScreen = true;
        var during = form.CurrentSettings();
        Assert.Equal((before.PaletteWidth, before.SolutionWidth), (during.PaletteWidth, during.SolutionWidth));
    }
}
