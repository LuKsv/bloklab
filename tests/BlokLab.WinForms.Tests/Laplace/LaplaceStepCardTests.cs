using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The card of a Laplace step (LDZ-007): rows in order, the badge of the table position, a collapsed helper step.</summary>
public sealed class LaplaceStepCardTests
{
    private static Solution Original(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out _));
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        return solution;
    }

    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(All(child)));

    [Theory]
    [InlineData(1, new[] { "Wynik" })]
    [InlineData(2, new[] { "Wzór ogólny", "Wynik" })]
    [InlineData(4, new[] { "Wzór ogólny", "Podstawiamy", "Podstawiamy", "Wynik" })]
    public void TheRows_AreGeneral_Substitute_Result(int count, string[] captions) =>
        Assert.Equal(captions, Enumerable.Range(0, count).Select(row => LaplaceStepCard.CaptionOf(row, count)));

    [Fact]
    public void AStepFromTheTable_HasTheBadge()
    {
        SolutionStep match = Original("(s+4)/(s^2+4*s+13)").Steps.Single(step => step.RuleId == "laplace.table.match");
        using var card = new LaplaceStepCard(match, _ => true);

        Assert.NotNull(card.ReferenceBadge);
        Assert.Matches("^[TW][0-9]+$", card.Reference);
        Assert.False(card.IsHelper);
        Assert.Null(card.ShowWorkButton);
        Assert.Equal(match.Formulas.Length, card.RowCaptions.Count);
        Assert.Equal(Ui.LaplaceStepResult, card.RowCaptions[^1].Text);
    }

    [Fact]
    public void AHelperStep_StartsCollapsed_WithShowWork()
    {
        SolutionStep helper = Original("F(s) = 2/(s^2(3s+1))").Steps.Single(step => step.Title == "współczynniki metodą porównania");
        using var card = new LaplaceStepCard(helper, _ => true);

        Assert.True(card.IsHelper);
        Assert.True(card.IsCollapsed);
        Assert.Equal(Ui.LaplaceShowWork, card.ShowWorkButton!.Text);

        card.ShowWorkButton.PerformClick();

        Assert.False(card.IsCollapsed);
        Assert.Equal(Ui.LaplaceHideWork, card.ShowWorkButton.Text);
    }

    [Fact]
    public void TheMainWay_CannotBeCollapsed()
    {
        SolutionStep sum = Original("F(s) = 2/(s^2(3s+1))").Steps.Single(step => step.Title == "Suma residuów");
        using var card = new LaplaceStepCard(sum, _ => true) { IsCollapsed = true };

        Assert.False(card.IsCollapsed);
    }

    [Fact]
    public void TheWindow_ShowsTheOriginalAsCards()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "F(s)=2/(s^2(3s+1))";
        Assert.True(form.Solve());

        LaplaceStepCard[] cards = [.. All(form).OfType<LaplaceStepCard>()];

        Assert.Equal(form.LastOriginal!.Steps.Length, cards.Length);
        Assert.Equal(Enumerable.Range(1, cards.Length), cards.Select(card => card.Step.Number));
        Assert.Contains(cards, card => card.IsHelper && card.IsCollapsed);
        Assert.Contains("2*t - 6 + 6*e^(-t/3)", TextFormatter.Format(form.LastOriginal.Result), StringComparison.Ordinal);
    }
}
