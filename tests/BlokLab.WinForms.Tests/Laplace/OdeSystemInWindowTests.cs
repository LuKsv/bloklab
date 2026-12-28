using BlokLab.Algebra.Display;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// Systems of differential equations in the window (LDZ-014): equations after semicolons, the steps with the matrix of
/// the system in s and Cramer's rule, the result of every unknown and one chart with a line for each.
/// </summary>
public sealed class OdeSystemInWindowTests
{
    // x + y = 1 + t and x − y = −1/2 + 3/2·e^(−2t): x = t/2 + 1/4 + 3/4·e^(−2t), y = t/2 + 3/4 − 3/4·e^(−2t).
    private const string System = "x' = -x + y; y' = x - y + 1; x(0) = 1; y(0) = 0";

    [Fact]
    public void ATwoByTwoSystem_IsSolved_WithTheMatrixAndCramer()
    {
        using var form = new LaplaceForm(Theme.Light) { EquationText = System };

        Assert.True(form.Solve(), form.Problem);

        Assert.NotNull(form.LastSystem);
        Assert.Null(form.LastSolution);
        string result = TextFormatter.Format(form.LastSystem!.Result);
        Assert.Contains("x(t) = 1/2*t + 1/4 + 3/4*e^(-2*t)", result, StringComparison.Ordinal);
        Assert.Contains("y(t) = 1/2*t + 3/4 - 3/4*e^(-2*t)", result, StringComparison.Ordinal);
        Assert.Contains(form.LastSystem.Steps, step => step.RuleId == "uklad.macierz" && step.Formulas.Any(f => f is MathNode.Equation { Sides: [MathNode.Product { Factors: [MathNode.Matrix, ..] }, ..] }));
        Assert.Contains(form.LastSystem.Steps, step => step.RuleId == "uklad.cramer");
    }

    [Fact]
    public void TheUnknowns_AreDrawnOnOneChart()
    {
        using var form = new LaplaceForm(Theme.Light) { EquationText = System };
        Assert.True(form.Solve(), form.Problem);

        using SolutionPlotForm? plot = form.ShowPlot();

        Assert.NotNull(plot);
        Assert.Equal(["x(t)", "y(t)"], plot!.Chart.Series.Select(s => s.Name));
        Assert.All(plot.Chart.Series, s => Assert.True(s.X.Count > 100));
        plot.Close();
    }

    [Fact]
    public void ASingleEquation_AfterASystem_ForgetsTheSystem()
    {
        using var form = new LaplaceForm(Theme.Light) { EquationText = System };
        Assert.True(form.Solve(), form.Problem);

        form.EquationText = "x' + x = 1";
        Assert.True(form.Solve(), form.Problem);

        Assert.Null(form.LastSystem);
        Assert.NotNull(form.LastSolution);
    }
}
