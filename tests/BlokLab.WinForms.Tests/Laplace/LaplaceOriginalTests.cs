using BlokLab.Algebra.Display;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>„Znajdź oryginał” in the Laplace window (LDZ-006): F(s) typed instead of an equation is inverted step by step.</summary>
public sealed class LaplaceOriginalTests
{
    [Fact]
    public void Task1_GivesTheOriginalOfTheSet_WithTheSteps()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "F(s)=2/(s^2(3s+1))";

        Assert.True(form.CanSolve);
        Assert.Equal("", form.Problem);
        Assert.True(form.Solve());

        Assert.Equal("f (t) = 2*t - 6 + 6*e^(-t/3)", TextFormatter.Format(form.LastOriginal!.Result!));
        Assert.Null(form.LastSolution);
        Assert.NotEmpty(form.StepTexts);
        Assert.Equal(Ui.LaplaceStatusSolved, form.StatusText);
    }

    [Fact]
    public void Task2_IsSolvedToo()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "Y(s)=2/((s+2)(s-3)^2)";

        Assert.True(form.Solve());
        Assert.Contains("2/25*e^(-2*t)", TextFormatter.Format(form.LastOriginal!.Result!), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEquation_IsStillSolvedAsAnEquation()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "x'+x=0";

        Assert.True(form.Solve());
        Assert.NotNull(form.LastSolution);
        Assert.Null(form.LastOriginal);
    }

    [Fact]
    public void AFunctionOfS_ShowsItsOwnStatus_AndNoConditions()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "1/(s+1)";

        Assert.Equal(Ui.LaplaceStatusOriginal, form.StatusText);
        Assert.Empty(form.ConditionBoxes);
    }
}
