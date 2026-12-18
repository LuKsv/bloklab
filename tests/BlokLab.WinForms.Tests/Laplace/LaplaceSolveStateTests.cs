using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>„Rozwiąż” is grey while there is nothing to solve, and its hint says why.</summary>
public class LaplaceSolveStateTests
{
    [Theory]
    [InlineData("", false, Ui.LaplaceSolveWhyEmpty)]
    [InlineData("x' + x = (1)/()", false, Ui.LaplaceSolveWhyPlace)]
    [InlineData("x' + x = )", false, Ui.LaplaceSolveWhyError)]
    [InlineData("x' + x = 1", true, Ui.LaplaceSolveReady)]
    public void TheButton_FollowsTheEquation(string equation, bool enabled, string hint)
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = equation;

        Assert.Equal(enabled, form.CanSolve);
        Assert.Equal(enabled, form.SolveButton.Enabled);
        Assert.Equal(hint, form.SolveHint);
    }

    [Fact]
    public void ANewWindow_StartsWithAGreyButton()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.False(form.CanSolve);
        Assert.Equal(Ui.LaplaceSolveWhyEmpty, form.SolveHint);
    }
}
