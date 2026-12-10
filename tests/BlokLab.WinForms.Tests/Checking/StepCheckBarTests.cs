using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Solutions;
using BlokLab.Algebra;
using BlokLab.Editing;
using BlokLab.WinForms.Checking;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Checking;

public class StepCheckBarTests
{
    private static MainForm Loaded(string example = "01-pojedyncza-petla.blok")
    {
        var form = new MainForm(() => false);
        form.OpenExample(example);
        return form;
    }

    // PerformClick does nothing on a control whose window was never shown.
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    [Fact]
    public void Bar_StartsWithTheTaskTab_AndCheckIsOffUntilThereIsAnEarlierVersion()
    {
        using MainForm form = Loaded();

        Assert.Equal([Document.TaskName], form.CheckBar.TabButtons.Select(tab => tab.Text));
        Assert.False(form.CheckBar.CheckButton.Enabled);
    }

    [Fact]
    public void MyStep_AddsAVersionTab_AndSelectingTabsSwitchesVersions()
    {
        using MainForm form = Loaded();

        Click(form.CheckBar.MyStepButton);

        Assert.Equal(["Zadanie", "Krok 1"], form.CheckBar.TabButtons.Select(tab => tab.Text));
        Assert.Equal(1, form.Editor.ActiveVersion);
        Assert.True(form.CheckBar.CheckButton.Enabled);
        Click(form.CheckBar.TabButtons[0]);
        Assert.Equal(0, form.Editor.ActiveVersion);
        Assert.False(form.CheckBar.CheckButton.Enabled);
    }

    [Fact]
    public void Check_OfACopy_SaysEquivalent_AndOfAWrongSign_SaysSoAndMarksTheJunction()
    {
        using MainForm form = Loaded();
        Click(form.CheckBar.MyStepButton);
        Click(form.CheckBar.CheckButton);
        Assert.Contains(form.CheckBar.Texts, text => text.StartsWith("✓", StringComparison.Ordinal));

        SumElement sum = form.Editor.Diagram.Elements.OfType<SumElement>().First();
        form.Editor.Apply(d => d.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(1, sum.Inputs[1] with { Sign = sum.Inputs[1].Sign == Sign.Plus ? Sign.Minus : Sign.Plus }) }), "Znak");
        Assert.DoesNotContain(form.CheckBar.Texts, text => text.StartsWith("✓", StringComparison.Ordinal));
        Click(form.CheckBar.CheckButton);

        Assert.Contains(form.CheckBar.Texts, text => text.StartsWith("✗", StringComparison.Ordinal));
        Assert.Equal(MistakeKind.WrongSign, form.StepChecks.Diagnosis!.Kind);
        Assert.Contains(form.Editor.Highlights, highlight => highlight.ElementIds.Contains(sum.Id));
    }

    [Fact]
    public void Hint_ShowsTheRule_ThenTheElements_ThenTheWholeStep()
    {
        using MainForm form = Loaded();

        Click(form.CheckBar.HintButton);
        string rule = form.StepChecks.HintStep!.Title;
        Assert.Contains(string.Format(Ui.HintRule, rule), form.CheckBar.Texts);
        Assert.DoesNotContain(form.CheckBar.Texts, text => text.StartsWith("Elementy:", StringComparison.Ordinal));
        Click(form.CheckBar.HintButton);
        Assert.Contains(form.CheckBar.Texts, text => text.StartsWith("Elementy:", StringComparison.Ordinal));
        int lines = form.CheckBar.Texts.Count();
        Click(form.CheckBar.HintButton);
        Assert.True(form.CheckBar.Texts.Count() > lines);
    }

    [Fact]
    public void AnswerCheck_SaysWhetherTheTypedTransferIsEquivalent()
    {
        using MainForm form = Loaded();
        Assert.True(form.Solve());
        TransferSolutions pair = form.Solutions.Transfers[0];
        string correct = TextFormatter(pair);

        form.SolutionPanel.AnswerField!.Text = correct;
        form.SolutionPanel.CheckAnswer(pair);
        Assert.Contains(Verdict(form, pair, correct).Message, form.SolutionPanel.Texts);
        Assert.True(Verdict(form, pair, correct).IsCorrect);
        Assert.False(Verdict(form, pair, "1").IsCorrect);
    }

    private static string TextFormatter(TransferSolutions pair) => BlokLab.Algebra.Display.TextFormatter.Format(pair.Equation!).Split('=', 2)[1].Trim();

    private static AnswerCheck Verdict(MainForm form, TransferSolutions pair, string answer) =>
        AnswerChecker.Check(form.Solutions.SolvedDiagram!, pair.InputName, pair.OutputName, answer);
}
