using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The „Zbadaj stabilność” button of the Wynik tab and the window it opens.</summary>
public sealed class StabilityButtonTests
{
    private const string PController = "wejścia: U\nwyjścia: Y\nU -> S1 -> K_p -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = 1/(s*(s+2))\n";

    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    private static MainForm Solved(string script)
    {
        var form = new MainForm(() => false);
        form.Editor.Load(BlokScriptParser.Parse(script), "test");
        Assert.True(form.Solve());
        return form;
    }

    [Fact]
    public void TheButton_IsOnTheResult_AndSendsTheDenominator()
    {
        using MainForm form = Solved(PController);
        string? received = null;
        form.SolutionPanel.StabilityRequested += (_, e) => received = e.Polynomial;

        Assert.NotNull(form.SolutionPanel.StabilityButton);
        Assert.Equal(Ui.StudyStability, form.SolutionPanel.StabilityButton!.Text);
        Click(form.SolutionPanel.StabilityButton);

        Assert.NotNull(received);
        Assert.Contains("K_p", received, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutADenominatorInS_ThereIsNoButton()
    {
        using MainForm form = Solved("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n");

        Assert.Null(form.SolutionPanel.StabilityButton);
    }

    [Fact]
    public void StudyingTheDenominatorOfExample12_GivesTheConditionOnKp()
    {
        using MainForm form = Solved(PController);
        string polynomial = form.Solutions.Transfers[0].StabilityInput!;
        using var window = new TasksForm(Theme.Light);

        Assert.True(window.Study(TaskTypeRegistry.Default.Find("stabilnosc")!, polynomial));

        Assert.Equal("stabilnosc", window.SelectedType.Id);
        Assert.Equal(polynomial, window.Input);
        Assert.Contains(window.Texts, text => text.Contains("K_p > 0", StringComparison.Ordinal));
    }
}
