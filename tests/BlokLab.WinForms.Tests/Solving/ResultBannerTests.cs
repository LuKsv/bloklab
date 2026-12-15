using BlokLab.Editing;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The result above the steps of the solution (UX-026).</summary>
public class ResultBannerTests
{
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    private static MainForm Solved()
    {
        var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        return form;
    }

    [Fact]
    public void OnTheStepsTab_TheResultComesBeforeTheTabsAndTheSteps()
    {
        using MainForm form = Solved();
        form.Solutions.Show(SolutionTab.Steps);

        Control[] items = [.. form.SolutionPanel.Content.Controls.Cast<Control>()];
        StackPanel banner = Assert.IsType<StackPanel>(form.SolutionPanel.ResultBanner);
        int bannerAt = Array.IndexOf(items, banner);
        Assert.True(bannerAt >= 0);
        Assert.All(items.Where(item => item is StepCard), card => Assert.True(Array.IndexOf(items, card) > bannerAt));
        Assert.Contains(banner.Controls.Cast<Control>(), control => control is ResultCard { Node: not null });
    }

    [Fact]
    public void TheBanner_ShowsTheBadgeOfTheChecks()
    {
        using MainForm form = Solved();
        form.Solutions.Show(SolutionTab.Steps);

        Assert.Contains(form.SolutionPanel.ResultBanner!.Controls.OfType<WrapLabel>(), label => label.Text.Contains("Sprawdzone", StringComparison.Ordinal) || label.Text.Contains("sprawdzony", StringComparison.Ordinal));
    }

    [Fact]
    public void TheButtons_AskForPdfAndPrint()
    {
        using MainForm form = Solved();
        form.Solutions.Show(SolutionTab.Steps);
        // A separate panel: the one of the window would open the save and print dialogs.
        using var panel = new SolutionPanel(form.Editor, form.Solutions, _ => true);
        int pdf = 0;
        int print = 0;
        panel.SavePdfRequested += (_, _) => pdf++;
        panel.PrintRequested += (_, _) => print++;

        Click(panel.PdfButton!);
        Click(panel.PrintButton!);

        Assert.Equal((1, 1), (pdf, print));
    }

    [Fact]
    public void TheResultTab_HasNoSecondCopyOfTheBanner()
    {
        using MainForm form = Solved();
        form.Solutions.Show(SolutionTab.Result);
        Assert.Null(form.SolutionPanel.ResultBanner);
        Assert.Null(form.SolutionPanel.PdfButton);
    }
}
