using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>Delayed forcing (LRR-013): a rectangular pulse and switching on later; the result by intervals and on the plot.</summary>
public sealed class DelayedForcingTests
{
    private static (OdeTask Task, OdeSolution Solution) Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    // Worked out by hand: before τ only the part without delays, from τ on the step response h(t − τ) is added.
    [Theory]
    [InlineData("x' + x = 1(t) - 1(t-2), x(0) = 0", "dla 0 ≤ t < 2:  x(t) = 1 - e^(-t)", "dla t ≥ 2:  x(t) = 1 - e^(-t) + (-1 + e^(-(t - 2)))")]
    [InlineData("x' + 2x = 1(t-1), x(0) = 0", "dla 0 ≤ t < 1:  x(t) = 0", "dla t ≥ 1:  x(t) = 1/2 - 1/2*e^(-2*(t - 1))")]
    [InlineData("x'' + 3x' + 2x = 1(t-1), x(0) = 0, x'(0) = 0", "dla 0 ≤ t < 1:  x(t) = 0", "dla t ≥ 1:  x(t) = 1/2 - e^(-(t - 1)) + 1/2*e^(-2*(t - 1))")]
    [InlineData("x' + x = 4*1(t) - 4*1(t-3), x(0) = 1", "dla 0 ≤ t < 3:  x(t) = 4 - 3*e^(-t)", "dla t ≥ 3:  x(t) = 4 - 3*e^(-t) + (-4 + 4*e^(-(t - 3)))")]
    public void TheResult_IsGivenByIntervals(string text, string before, string after)
    {
        (_, OdeSolution solution) = Solve(text);
        string[] lines = [.. solution.Solution.Steps.Single(step => step.Title == "Wynik").Formulas.Select(TextFormatter.Format)];

        Assert.Equal([before, after], lines[1..]);
    }

    [Theory]
    [InlineData("x' + x = 1(t) - 1(t-2), x(0) = 0")]
    [InlineData("x' + 2x = 1(t-1), x(0) = 0")]
    [InlineData("x'' + 3x' + 2x = 1(t-1), x(0) = 0, x'(0) = 0")]
    [InlineData("x' + x = 4*1(t) - 4*1(t-3), x(0) = 1")]
    public void ThePlot_AgreesWithTheSimulation(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);
        double end = OdePlot.EndTime(solution)!.Value;

        IReadOnlyList<(double Time, double Value)> exact = OdePlot.Curve(solution, end)!;
        IReadOnlyList<(double Time, double Value)> simulated = OdeRk45.Simulate(task.Equation, task.ConditionsOrZero(), end, OdePlot.SimulationPoints)!;

        Assert.True(end > solution.Shifted.Max(part => part.Delay.ToDouble()), $"{end}");
        Assert.All(simulated, point => Assert.Equal(exact[(int)Math.Round(point.Time / end * OdePlot.CurvePoints)].Value, point.Value, 7));
    }

    [Fact]
    public void ARectangularPulse_EndsAtZero()
    {
        (_, OdeSolution solution) = Solve("x' + x = 1(t) - 1(t-2), x(0) = 0");

        Assert.Equal(0, OdePlot.Final(solution)!.Value, 12);
        Assert.True(OdePlot.EndTime(solution) >= 7);
    }
}
