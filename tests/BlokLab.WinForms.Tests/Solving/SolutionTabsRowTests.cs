using System.Drawing;
using BlokLab.Editing;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The tabs of the solution (Wynik, Krok po kroku, Mason, Równania, Liczbowo) stand in one row in the panel of the default layout (NAP-056).</summary>
public class SolutionTabsRowTests
{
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
    }
}
