using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window has no toolbar with a lone word „Rozwiąż”: solving is in the menu and in the button under the task.</summary>
public class LaplaceToolBarTests
{
    [Fact]
    public void ThereIsNoToolbar_AndSolvingStaysInTheMenuAndTheButton()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        Assert.False(form.ToolBar.Visible);
        Assert.Empty(form.ToolBar.Items);
        Assert.True(form.SolveButton.Visible);
        ToolStripMenuItem task = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.DropDownItems.OfType<ToolStripMenuItem>().Any(inner => inner.Text == Ui.LaplaceSolve));
        Assert.NotNull(task);
    }
}
