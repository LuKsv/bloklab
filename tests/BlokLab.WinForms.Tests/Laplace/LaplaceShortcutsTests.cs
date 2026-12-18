using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>F1 in the window „Transformata Laplace’a” shows the keys of the equation field, not those of the canvas.</summary>
public class LaplaceShortcutsTests
{
    [Fact]
    public void F1_ShowsTheKeysOfTheEquationField()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        ToolStripMenuItem help = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuHelpWindows);
        Assert.Equal(Keys.F1, help.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.LaplaceMenuShortcuts).ShortcutKeys);

        using BlokLab.WinForms.Help.ShortcutHelpForm window = Assert.IsType<BlokLab.WinForms.Help.ShortcutHelpForm>(form.ShowShortcutHelp());
        string[] lines = [.. window.ShortcutList.Items.Cast<ListViewItem>().Select(item => string.Join(" | ", item.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(sub => sub.Text)))];

        Assert.Contains(lines, line => line.Contains('/') && line.Contains(Ui.LaplaceKeyFraction, StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains('^') && line.Contains(Ui.LaplaceKeyPower, StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("Ctrl+Z", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("Enter", StringComparison.Ordinal) && line.Contains(Ui.LaplaceSolve, StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Contains(Ui.ShortcutAddBlock, StringComparison.Ordinal));
    }

    [Fact]
    public void TheRegistry_DescribesEveryKeyOnce()
    {
        var help = LaplaceShortcuts.Create().Help;

        Assert.Equal(help.Length, help.Select(line => line.Description).Distinct().Count());
        Assert.All(help, line => Assert.False(string.IsNullOrWhiteSpace(line.Keys)));
    }
}
