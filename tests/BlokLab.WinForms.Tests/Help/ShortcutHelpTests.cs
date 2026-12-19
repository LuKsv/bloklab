using BlokLab.Editing;
using BlokLab.WinForms.Help;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Help;

public class ShortcutHelpTests
{
    [Fact]
    public void List_EqualsTheRegistry_InGroupsWithThePolishNames()
    {
        using var form = new MainForm(() => false);
        using var window = new ShortcutHelpForm(form.Shortcuts, Theme.Light);

        Assert.Equal(
            form.Shortcuts.Help.Select(item => (item.Keys, item.Description)),
            window.ShortcutList.Items.Cast<ListViewItem>().Select(item => (item.SubItems[0].Text, item.SubItems[1].Text)));
        ShortcutGroup[] groups = [.. form.Shortcuts.Help.Select(item => item.Group).Distinct()];
        Assert.Equal(groups.Select(ShortcutHelpForm.GroupName), window.ShortcutList.Groups.Cast<ListViewGroup>().Select(group => group.Header));
        Assert.All(window.ShortcutList.Items.Cast<ListViewItem>(), item => Assert.NotNull(item.Group));
    }

    [Fact]
    public void Registry_HasTheFourGroupsOfTheWebsiteAndTheHelpKey()
    {
        using var form = new MainForm(() => false);

        ShortcutGroup[] groups = [.. form.Shortcuts.Help.Select(item => item.Group).Distinct()];

        Assert.Contains(ShortcutGroup.Elements, groups);
        Assert.Contains(ShortcutGroup.Editing, groups);
        Assert.Contains(ShortcutGroup.View, groups);
        Assert.Contains(ShortcutGroup.Solving, groups);
        Assert.Contains(form.Shortcuts.Help, item => item.Group == ShortcutGroup.Help && item.Keys.Contains('?', StringComparison.Ordinal) && item.Description == Ui.ShortcutHelp);
    }

    [Fact]
    public void QuestionMark_OpensTheWindow_AndAgainClosesIt_ButNotWhileTyping()
    {
        using var form = new MainForm(() => false);

        Assert.False(form.HandleShortcut(Keys.OemQuestion | Keys.Shift, isTextInput: true));
        Assert.Null(form.ShortcutHelpWindow);
        Assert.True(form.HandleShortcut(Keys.OemQuestion | Keys.Shift, isTextInput: false));
        Assert.NotNull(form.ShortcutHelpWindow);
        ShortcutHelpForm opened = form.ShortcutHelpWindow!;
        Assert.True(form.HandleShortcut(Keys.OemQuestion | Keys.Shift, isTextInput: false));

        Assert.True(opened.IsDisposed || form.ShortcutHelpWindow is null);
    }

    [Fact]
    public void Window_ClosesWithEscapeAndEnter_AndKnowsTheHelpKey()
    {
        using var form = new MainForm(() => false);
        using var window = new ShortcutHelpForm(form.Shortcuts, Theme.Light);

        Assert.Same(window.CloseButton, window.CancelButton);
        Assert.Same(window.CloseButton, window.AcceptButton);
        Assert.True(ShortcutHelpForm.IsHelpKey(Keys.OemQuestion | Keys.Shift));
        Assert.False(ShortcutHelpForm.IsHelpKey(Keys.OemQuestion));
    }

    [Fact]
    public void HelpMenu_HasTheShortcutsItem_BeforeAbout()
    {
        using var form = new MainForm(() => false);
        ToolStripMenuItem help = form.MainMenuStrip!.Items.Cast<ToolStripItem>().OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuHelpWindows);

        string[] texts = [.. help.DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text ?? "")];

        Assert.Equal([Ui.MenuWelcome, Ui.ShortcutHelpTitle, Ui.MenuReportProblem, Ui.MenuAbout], texts);
    }

    [Fact]
    public void CloseButton_HasTheUsualHeight_NotTheWholeBar()
    {
        using var form = new MainForm(() => false);
        using var window = new ShortcutHelpForm(form.Shortcuts, Theme.Light);
        window.PerformLayout();

        Assert.Equal(window.LogicalToDeviceUnits(34), window.CloseButton.Height);
        Assert.True(window.CloseButton.Parent!.Height > window.CloseButton.Height + window.LogicalToDeviceUnits(16));
    }

    [Fact]
    public void Search_NarrowsTheList_AndAnEmptySearchShowsEverything()
    {
        using var form = new MainForm(() => false);
        using var window = new ShortcutHelpForm(form.Shortcuts, Theme.Light);
        int all = window.ShortcutList.Items.Count;
        ShortcutHelpItem first = form.Shortcuts.Help[0];

        window.Filter = first.Description.ToUpperInvariant();

        Assert.InRange(window.ShortcutList.Items.Count, 1, all - 1);
        Assert.All(window.ShortcutList.Items.Cast<ListViewItem>(), item =>
            Assert.True(item.SubItems[0].Text.Contains(window.Filter, StringComparison.CurrentCultureIgnoreCase)
                || item.SubItems[1].Text.Contains(window.Filter, StringComparison.CurrentCultureIgnoreCase)));

        window.Filter = "zzz-nie-ma-takiego";
        Assert.Empty(window.ShortcutList.Items);

        window.Filter = string.Empty;
        Assert.Equal(all, window.ShortcutList.Items.Count);
    }
}
