using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The kind „Równanie różniczkowe” in the window (LDZ-012): the explainer gives the blocks as on the classes, from the
/// transforms to x(t) and the check; tasks 3–6 of the user's set give the results of docs/STYL.md §4.
/// </summary>
public sealed class OdeInWindowTests
{
    private static LaplaceForm Solved(string equation, params string[] conditions)
    {
        var form = new LaplaceForm(Theme.Light) { EquationText = equation };
        for (int k = 0; k < conditions.Length; k++)
        {
            form.ConditionBoxes[k].Text = conditions[k];
        }

        Assert.True(form.Solve(), form.Problem);
        return form;
    }

    // docs/STYL.md §4, set 1, tasks 3–6 (checked by two methods).
    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t)", new[] { "2" }, "z(t) = 2*e^(-t)*(1 + t)")]
    [InlineData("3x' + e^(-t) + x = 4", new[] { "1" }, "x(t) = 4 - 7/2*e^(-t/3) + 1/2*e^(-t)")]
    [InlineData("v'' + 4v' + 4v = 0", new[] { "2", "4" }, "v(t) = 2*e^(-2*t)*(1 + 4*t)")]
    [InlineData("y'' + 4y' + 13y = 0", new[] { "1", "0" }, "y(t) = e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))")]
    public void Tasks3To6_GiveTheResultsOfTheSet(string equation, string[] conditions, string expected)
    {
        using LaplaceForm form = Solved(equation, conditions);

        Assert.Equal(expected, TextFormatter.Format(form.LastSolution!.Solution.Result));
    }

    [Fact]
    public void TheSteps_GoFromTheTransformsToTheResultAndTheCheck()
    {
        using LaplaceForm form = Solved("y'' + 4y' + 13y = 0", "1", "0");

        IReadOnlyList<OdeBlock> blocks = OdeExplainer.Blocks(form.LastSolution!.Solution.Steps);
        Assert.Equal(OdeBlock.Given, blocks[0]);
        Assert.Contains(OdeBlock.Elements, blocks);
        Assert.Contains(OdeBlock.Inverse, blocks);
        Assert.Equal(OdeBlock.Check, blocks[^1]);
        Assert.Equal([.. blocks.Order()], blocks);
    }

    [Fact]
    public void Task6_CanBePlotted()
    {
        using LaplaceForm form = Solved("y'' + 4y' + 13y = 0", "1", "0");

        using SolutionPlotForm? plot = form.ShowPlot();

        Assert.NotNull(plot);
        plot!.Close();
    }
}
