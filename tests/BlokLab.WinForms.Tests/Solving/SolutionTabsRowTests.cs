using System.Drawing;
using BlokLab.Editing;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>
/// The tabs of the solution (Wynik, Krok po kroku, Mason, Równania, Liczbowo) stand in one row in the panel of the default layout
/// (NAP-056), and every tab shows its whole text, also when a scroll bar takes part of the panel.
/// </summary>
public class SolutionTabsRowTests
{
    // A flat button cuts its text when it is narrower than its preferred width (the text plus its frame and inner margin).
    private static void AssertWhole(Button tab) =>
        Assert.True(tab.Width >= tab.GetPreferredSize(Size.Empty).Width, $"„{tab.Text}”: {tab.Width} px, the text needs {tab.GetPreferredSize(Size.Empty).Width} px.");

    [Fact]
    public void TheTabs_StandInOneRow_AtTheDefaultWidthOfThePanel()
    {
        var editor = new EditorState(Ui.EditorTexts);
        editor.Load(ExampleFiles.Load(ExampleFiles.FileNames.Single(file => file.StartsWith("07", StringComparison.Ordinal))), "07");
        var solutions = new SolutionState(editor, Ui.EditorTexts);
        Assert.True(solutions.Solve());
        using var panel = new SolutionPanel(editor, solutions, _ => true) { Size = new Size(MainForm.DefaultSolutionWidth, 700) };
        panel.ApplyTheme(Theme.Light);
        panel.PerformLayout();

        IReadOnlyList<Button> tabs = panel.TabButtons;
        Assert.Equal(5, tabs.Count);
        Assert.All(tabs, tab => Assert.Equal(tabs[0].Top, tab.Top));
        Control bar = tabs[0].Parent!;
        Assert.True(tabs[^1].Right <= bar.ClientSize.Width, $"{tabs[^1].Right} > {bar.ClientSize.Width}");
        Assert.True(bar.Right <= panel.ClientSize.Width, $"{bar.Right} > {panel.ClientSize.Width}");
        Assert.All(tabs, AssertWhole);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(260)]
    [InlineData(320)]
    public void InANarrowPanel_EveryTabIsSeenWhole_InSmallerTypeOrOnASecondRow(int width)
    {
        var editor = new EditorState(Ui.EditorTexts);
        editor.Load(ExampleFiles.Load(ExampleFiles.FileNames.Single(file => file.StartsWith("07", StringComparison.Ordinal))), "07");
        var solutions = new SolutionState(editor, Ui.EditorTexts);
        Assert.True(solutions.Solve());
        using var panel = new SolutionPanel(editor, solutions, _ => true) { Size = new Size(width, 700) };
        panel.ApplyTheme(Theme.Light);
        panel.PerformLayout();

        IReadOnlyList<Button> tabs = panel.TabButtons;
        var bar = (FlowLayoutPanel)tabs[0].Parent!;
        Assert.False(bar.HorizontalScroll.Visible);
        Assert.All(tabs, tab =>
        {
            Assert.True(tab.Right <= bar.ClientSize.Width, $"{tab.Text}: {tab.Right} > {bar.ClientSize.Width}");
            Assert.True(tab.Bottom <= bar.ClientSize.Height, $"{tab.Text}: {tab.Bottom} > {bar.ClientSize.Height}");
            AssertWhole(tab);
        });
    }

    [Fact]
    public void WithAVerticalScrollBar_TheTabsStayInOneRow_AndTheColumnFillsTheRestOfThePanel()
    {
        // The Krok po kroku tab is longer than the panel; the column used to lose the width of the scroll bar twice and Liczbowo went to a second row,
        // and then the tabs kept one row by cutting their texts („Wyni”, „Maso”).
        using var form = new MainForm(() => false) { Size = new Size(1400, 900) };
        form.Show();
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        form.SolutionPanel.TabButtons[1].PerformClick();
        Application.DoEvents();

        IReadOnlyList<Button> tabs = form.SolutionPanel.TabButtons;
        var scroll = (ScrollableControl)form.SolutionPanel.Content.Parent!;
        Assert.True(scroll.VerticalScroll.Visible);
        Assert.All(tabs, tab => Assert.Equal(tabs[0].Top, tab.Top));
        Assert.All(tabs, AssertWhole);
        Assert.Equal(scroll.ClientSize.Width, form.SolutionPanel.Content.Width);
        form.Close();
    }
}
