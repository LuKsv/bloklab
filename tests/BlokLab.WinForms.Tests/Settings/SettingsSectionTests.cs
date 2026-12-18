using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Settings;

/// <summary>„Zawsze otwieraj dział” names the section of the window, wraps inside the window, and the settings open from the Laplace window too.</summary>
public class SettingsSectionTests
{
    private static void AssertFits(SettingsForm window)
    {
        CheckBox box = window.AlwaysSectionBox;
        GroupBox group = window.StartGroup;
        Assert.True(box.Right <= group.ClientSize.Width, $"{box.Right} > {group.ClientSize.Width}");
        Assert.True(box.Bottom <= group.Height, $"{box.Bottom} > {group.Height}");
        Assert.True(group.Right <= window.ClientSize.Width);
        Assert.True(group.Bottom <= window.ClientSize.Height);

        // The whole text is in the box: one line would be wider than the box, so it is wrapped onto more lines.
        int oneLine = TextRenderer.MeasureText(box.Text, box.Font).Width;
        if (oneLine > box.Width)
        {
            Assert.True(box.Height >= box.Font.Height * 2, $"wysokość {box.Height}");
        }

        Size needed = TextRenderer.MeasureText(box.Text, box.Font, new Size(SettingsForm.TextWidth(box), int.MaxValue), TextFormatFlags.WordBreak);
        Assert.True(needed.Height <= box.Height && needed.Width <= SettingsForm.TextWidth(box), $"{needed} > {box.Size}");
    }

    [Fact]
    public void ForTheLaplaceWindow_TheBoxNamesLaplace_AndFits()
    {
        using LaplaceForm form = new(Theme.Light);
        using SettingsForm window = new(form);

        Assert.Contains(Ui.SectionLaplace, window.AlwaysSectionBox.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(Ui.SectionBlocks, window.AlwaysSectionBox.Text, StringComparison.Ordinal);
        AssertFits(window);
    }

    [Fact]
    public void ForTheBlockDiagrams_TheBoxNamesThem_AndFits()
    {
        using MainForm form = new(() => false);
        using SettingsForm window = new(form);

        Assert.Contains(Ui.SectionBlocks, window.AlwaysSectionBox.Text, StringComparison.Ordinal);
        AssertFits(window);
        Assert.True(window.ShownGroups.Count() > 2);
    }

    [Fact]
    public void TheLaplaceWindow_GetsOnlyTheThemeAndTheStart()
    {
        using LaplaceForm form = new(Theme.Light);
        using SettingsForm window = new(form);

        Assert.Equal([Ui.ThemeLabel, Ui.SettingsStart], window.ShownGroups.Select(group => group.Text));
    }

    [Fact]
    public void TheBox_RemembersTheLaplaceSection()
    {
        using LaplaceForm form = new(Theme.Light);
        using SettingsForm window = new(form);
        Assert.False(window.AlwaysSectionBox.Checked);

        window.AlwaysSectionBox.Checked = true;
        Assert.Equal("laplace", form.AlwaysSection);

        window.AlwaysSectionBox.Checked = false;
        Assert.Null(form.AlwaysSection);
    }

    [Fact]
    public void TheThemeChosenInTheSettings_RecoloursTheLaplaceWindow()
    {
        using LaplaceForm form = new(Theme.Light) { SystemPrefersDark = () => false };
        using SettingsForm window = new(form);

        window.Choices.Single(radio => radio.Tag is ThemeMode.Dark).Checked = true;

        Assert.Equal(ThemeMode.Dark, form.ThemeChoice);
        Assert.Equal(Theme.Dark.Bg, form.BackColor);
    }

    [Fact]
    public void TheLaplaceFileMenu_HasTheSettings()
    {
        using LaplaceForm form = new(Theme.Light);
        ToolStripMenuItem file = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuFile);

        Assert.Contains(file.DropDownItems.Cast<ToolStripItem>(), item => item.Text == Ui.MenuSettings && item.Available);
    }
}
