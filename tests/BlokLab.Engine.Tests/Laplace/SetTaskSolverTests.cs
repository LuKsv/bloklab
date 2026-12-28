using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The tasks of a set solved one by one (LDZ-018): an original, an equation (with its plot data), a system, an error.</summary>
public sealed class SetTaskSolverTests
{
    private static SolvedSetTask Solve(string text) => SetTaskSolver.Solve(TaskSetParser.Split("1. " + text)[0]);

    [Fact]
    public void AnFOfS_GivesItsOriginal()
    {
        SolvedSetTask task = Solve("F(s) = 1/(s+1)");

        Assert.Null(task.Error);
        Assert.Null(task.Equation);
        Assert.Contains("e^(-t)", TextFormatter.Format(task.Solution!.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEquation_IsSolved_WithItsSolutionForThePlot()
    {
        SolvedSetTask task = Solve("x' + 2x = 0, x(0+) = 1");

        Assert.Null(task.Error);
        Assert.NotNull(task.Equation);
        Assert.Equal("x(t) = e^(-2*t)", TextFormatter.Format(task.Solution!.Result));
    }

    [Fact]
    public void ASystem_IsSolvedForEveryUnknown()
    {
        SolvedSetTask task = Solve("x' = y; y' = -x, x(0+) = 1, y(0+) = 0");

        Assert.Null(task.Error);
        Assert.Null(task.Equation);
        Assert.Contains("y(t) =", TextFormatter.Format(task.Solution!.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongTask_GivesAPolishReason()
    {
        SolvedSetTask task = Solve("x' + = 2");

        Assert.Null(task.Solution);
        Assert.False(string.IsNullOrWhiteSpace(task.Error));
    }
}
