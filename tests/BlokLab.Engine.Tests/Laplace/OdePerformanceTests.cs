using System.Diagnostics;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Time limits (LRR-022): an equation up to order 6 with all its checks under 500 ms, a 3×3 system under 1 s, and a
/// simulation with a limit of steps. The time is the best of three runs after a warm-up, so the compilation of the
/// code on the first call is not counted.
/// </summary>
[Collection(PerfCollection.Name)]
public sealed class OdePerformanceTests
{
    private static long BestOfThree(Action action)
    {
        action();
        long best = long.MaxValue;
        for (int run = 0; run < 3; run++)
        {
            var watch = Stopwatch.StartNew();
            action();
            best = Math.Min(best, watch.ElapsedMilliseconds);
        }

        return best;
    }

    [Theory]
    [InlineData("x'''''' - x = 0, x(0) = 1")]
    [InlineData("x'''''' + 3x'''' + 3x'' + x = sin(t)")]
    [InlineData("x'''''' + 6x''''' + 15x'''' + 20x''' + 15x'' + 6x' + x = 1")]
    [InlineData("x'''''' + 21x''''' + 175x'''' + 735x''' + 1624x'' + 1764x' + 720x = e^(-7t), x(0) = 1, x'(0) = 2")]
    public void Order6_WithAllChecks_TakesLessThanHalfASecond(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        OdeSolution? solution = null;

        long milliseconds = BestOfThree(() => Assert.True(OdeExplainer.TryExplain(task, DetailLevel.Normal, out solution, out _)));

        Assert.Contains("podstawienie do równania", solution!.Solution.VerifiedBy);
        Assert.Contains("metoda klasyczna", solution.Solution.VerifiedBy);
        Assert.True(milliseconds < 500, $"{milliseconds} ms");
    }

    [Theory]
    [InlineData("x' = y; y' = z; z' = -6x - 11y - 6z; x(0) = 1; y(0) = 0; z(0) = 0")]
    [InlineData("x' = -x + y + 1; y' = x - 2y + z; z' = y - 3z + sin(t); x(0) = 1; y(0) = 2; z(0) = 3")]
    public void ASystem3x3_TakesLessThanASecond(string text)
    {
        Assert.True(OdeParser.TryParseSystem(text, out OdeSystem? system, out var error), error?.Message);

        long milliseconds = BestOfThree(() => Assert.True(OdeSystemSolver.TrySolve(system, out Solution? _, out string? message), message));

        Assert.True(milliseconds < 1000, $"{milliseconds} ms");
    }

    [Fact]
    public void AStiffEquation_IsNotSimulated_AndTheLimitKeepsItQuick()
    {
        Assert.True(OdeParser.TryParse("x'' + 1000001x' + 1000000x = 0, x(0) = 1", out OdeTask? task, out _));
        var watch = Stopwatch.StartNew();

        Assert.Null(OdeRk45.Simulate(task.Equation, task.ConditionsOrZero()));

        Assert.True(watch.ElapsedMilliseconds < 1000, $"{watch.ElapsedMilliseconds} ms");
        Assert.True(OdeExplainer.TryExplain(task, DetailLevel.Normal, out OdeSolution? solution, out _));
        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.DoesNotContain(solution.Solution.VerifiedBy, item => item.StartsWith("symulacja", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDerivatives_AreTheSameAsOneByOne()
    {
        Assert.True(OdeParser.TryParse("x'' + 2x' + 5x = t*sin(2t), x(0) = 1", out OdeTask? task, out _));
        Assert.True(OdeExplainer.TryExplain(task, DetailLevel.Normal, out OdeSolution? solution, out _));

        var all = TimeCalculus.Derivatives(solution.Result, 5);

        Assert.Equal(6, all.Length);
        for (int k = 0; k <= 5; k++)
        {
            Assert.Equal(TimeCalculus.Derivative(solution.Result, k), all[k]);
        }
    }
}
