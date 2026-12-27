using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>X(s) as a sum of simple parts (LRR-005, docs/STYL.md §2 pt 5): tasks 3–6 as on paper and 10 others whose parts add up to X(s).</summary>
public sealed class FractionsStepTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), out OdeSolution? solution, out string? message), message);
        return solution;
    }

    private static string[] Lines(OdeSolution solution) =>
        [.. solution.Solution.Steps.Single(step => step.Title.EndsWith("jako suma prostych części", StringComparison.Ordinal)).Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task4_ThePartsFromTheTransformations_AreKeptApart()
    {
        string[] lines = Lines(Solve("3x' + e^(-t) + x = 4, x(0+) = 1"));

        Assert.Equal("X(s) = X₁(s) + X₂(s) + X₃(s)", lines[0]);
        Assert.Equal("X₁(s) = 4/(s(3s + 1))", lines[1]);
        Assert.Equal("X₂(s) = −1/((3s + 1)(s + 1))", lines[2]);
        Assert.Equal("X₃(s) = 3/(3s + 1)", lines[3]);
        Assert.Contains(lines, line => line.StartsWith("X₁(s) = ", StringComparison.Ordinal) && line.Contains("A/s", StringComparison.Ordinal));
    }

    [Fact]
    public void Task4_StillGivesTheResultOfTheSet()
    {
        OdeSolution solution = Solve("3x' + e^(-t) + x = 4, x(0+) = 1");

        Assert.Equal("x(t) = 4 − (7/2)e^(−t/3) + (1/2)e^(−t)", UnicodeFormatter.Format(solution.Solution.Result));
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.Empty(solution.Solution.Warnings);
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "Z(s) = (2(s + 1) + 2)/(s + 1)² = 2/(s + 1) + 2/(s + 1)²")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "V(s) = (2(s + 2) + 8)/(s + 2)² = 2/(s + 2) + 8/(s + 2)²")]
    public void OnePole_TheNumeratorIsRewrittenUnderTheDenominator(string text, string line) =>
        Assert.Contains(line, Lines(Solve(text)));

    [Fact]
    public void Task6_TheSquareIsCompleted_WithTheFactorOmegaOverOmega()
    {
        string joined = string.Join(" | ", Lines(Solve("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0")));

        Assert.Contains("(s + 2)² + 3²", joined, StringComparison.Ordinal);
        Assert.Contains("(2/3)", joined, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x' + 2x = 1, x(0) = 0")]
    [InlineData("x' + x = e^(-2t), x(0) = 1")]
    [InlineData("x'' + 3x' + 2x = 1, x(0) = 0, x'(0) = 0")]
    [InlineData("x'' + 3x' + 2x = e^(-3t), x(0) = 1, x'(0) = 0")]
    [InlineData("x'' + x = sin(2t), x(0) = 0, x'(0) = 1")]
    [InlineData("x'' + 2x' + 5x = 1, x(0) = 0, x'(0) = 0")]
    [InlineData("x'' + 4x = 4, x(0) = 1, x'(0) = 0")]
    [InlineData("x''' + x' = 1, x(0) = 0, x'(0) = 0, x''(0) = 0")]
    [InlineData("2x' + x = 3 - e^(-t), x(0) = 2")]
    [InlineData("x'' - x = t, x(0) = 0, x'(0) = 0")]
    public void TheParts_AddUpToX(string text)
    {
        OdeSolution solution = Solve(text);
        RationalFunction back = solution.Result.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());

        Assert.True((back - solution.Transform).IsZero, text);
        Assert.Contains("transformata wyniku", solution.Solution.VerifiedBy);
        Assert.Empty(solution.Solution.Warnings);
    }
}
