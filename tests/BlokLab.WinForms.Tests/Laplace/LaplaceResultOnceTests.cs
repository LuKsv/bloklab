using BlokLab.Algebra.Display;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The result is framed once in its step and pinned once above the steps, without a second card at the end.</summary>
public class LaplaceResultOnceTests
{
    [Fact]
    public void TheResult_IsOnceInTheSteps_AndOnceInThePinnedBar()
    {
        using LaplaceForm form = new(Theme.Light);
        Assert.True(form.ShowExample("x' + x = 0, x(0) = 1"), form.Problem);

        string result = TextFormatter.Format(form.LastSolution!.Solution.Result);
        Assert.Equal("x(t) = e^(-t)", result);
        string[] steps = [.. form.StepTexts];
        Assert.Single(steps, text => text.StartsWith("x(t) =", StringComparison.Ordinal) && text.Contains("e^(-t)", StringComparison.Ordinal));
        Assert.DoesNotContain(steps, text => text == Ui.SolutionResultTitle);
        Assert.Equal(result, form.SolutionTexts.First());
        Assert.NotNull(form.PinnedResult);
        Assert.Equal(result, TextFormatter.Format(form.PinnedResult!));
    }

    [Fact]
    public void ThePinnedBar_IsEmpty_BeforeSolving()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.Null(form.PinnedResult);
    }
}
