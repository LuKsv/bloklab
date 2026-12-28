using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The result in its frame with the badge „Sprawdzone N metodami” (LDZ-010); methods that disagree hide the result.</summary>
public sealed class VerifiedBadgeTests
{
    private static Solution Original(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out _));
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        return solution;
    }

    [Theory]
    [InlineData(1, "✓ Sprawdzone 1 metodą")]
    [InlineData(3, "✓ Sprawdzone 3 metodami")]
    [InlineData(5, "✓ Sprawdzone 5 metodami")]
    public void TheBadge_CountsTheMethods(int count, string expected) => Assert.Equal(expected, VerifiedBadge.Text(count));

    [Fact]
    public void TheBadge_ListsTheMethodsOfTheSolution()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "F(s)=(s+4)/(s^2+4*s+13)";

        Assert.True(form.Solve());

        Solution solution = form.LastOriginal!;
        Assert.True(solution.VerifiedBy.Length >= 2);
        Assert.Equal(VerifiedBadge.Text(solution.VerifiedBy.Length), form.VerifiedBadgeText);
        Assert.Equal(solution.VerifiedBy.Select(method => "✓ " + method), form.VerifiedList.Split(Environment.NewLine));
        Assert.NotNull(form.PinnedResult);
    }

    [Fact]
    public void MethodsThatDisagree_HideTheResult()
    {
        using LaplaceForm form = new(Theme.Light);
        Solution good = Original("F(s)=(s+4)/(s^2+4*s+13)");
        SolutionStep check = good.Steps.Last(step => step.Kind == StepKind.Check);
        Solution bad = new(
            good.Title,
            good.Method,
            good.Steps.Select(step => step == check ? new SolutionStep(step.Number, step.Title, step.RuleId, step.Body, step.Formulas, kind: StepKind.Check, verdict: "niezgodne z transformatą: to błąd programu") : step),
            good.Result,
            good.Warnings,
            good.VerifiedBy);

        Assert.True(VerifiedBadge.IsConsistent(good));
        Assert.False(VerifiedBadge.IsConsistent(bad));
        Assert.False(form.ShowOriginal(bad));
        Assert.Null(form.PinnedResult);
        Assert.Null(form.LastOriginal);
        Assert.Equal("", form.VerifiedBadgeText);
        Assert.Equal(Ui.SolutionInconsistent, form.Problem);
    }

    [Fact]
    public void AnEquation_KeepsItsCheckLine_WithoutTheBadge()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "F(s)=(s+4)/(s^2+4*s+13)";
        Assert.True(form.Solve());
        form.EquationBox.Text = "x' + x = 1(t), x(0) = 0";

        Assert.True(form.Solve());

        Assert.Equal("", form.VerifiedBadgeText);
        Assert.NotNull(form.PinnedResult);
    }
}
