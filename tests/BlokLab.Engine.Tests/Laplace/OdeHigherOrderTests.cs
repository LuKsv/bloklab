using System.Diagnostics;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Equations of order 3–6 with mixed poles (LRR-020): exact results checked by substitution, the classical method and the
/// simulation; a long decomposition does not run out of letters; above <see cref="OdeLimits"/> a Polish message, quickly.
/// </summary>
[Collection(PerfCollection.Name)]
public sealed class OdeHigherOrderTests
{
    private static (OdeSolution Solution, long Milliseconds) Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        var watch = Stopwatch.StartNew();
        Assert.True(OdeExplainer.TryExplain(task, DetailLevel.Normal, out OdeSolution? solution, out string? message), message);
        return (solution, watch.ElapsedMilliseconds);
    }

    [Theory]
    [InlineData("x''' + 3x'' + 3x' + x = 1", "x(t) = 1 − e^(−t) − te^(−t) − (1/2)t²e^(−t)")]
    [InlineData("x''' - x'' + x' - x = 0, x(0) = 1", "x(t) = (1/2)e^(t) + (1/2)cos(t) − (1/2)sin(t)")]
    [InlineData("y'''' + 2y'' + y = 0, y(0) = 1", "y(t) = cos(t) + (1/2)tsin(t)")]
    [InlineData("x'''' + 5x'' + 4x = 0, x(0) = 1, x'(0) = 0, x''(0) = 0, x'''(0) = 0", "x(t) = (4/3)cos(t) − (1/3)cos(2t)")]
    public void Order3And4_WithMixedPoles_AreSolvedAndChecked(string text, string result)
    {
        (OdeSolution solution, long milliseconds) = Solve(text);

        Assert.Equal(result, UnicodeFormatter.Format(solution.Solution.Result));
        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.Contains("metoda klasyczna", solution.Solution.VerifiedBy);
        Assert.True(milliseconds < 3000, $"{milliseconds} ms");
    }

    [Theory]
    [InlineData("x'''''' - x = 0, x(0) = 1")]
    [InlineData("x'''''' + 3x'''' + 3x'' + x = sin(t)")]
    public void Order6_IsSolvedAndChecked(string text)
    {
        (OdeSolution solution, long milliseconds) = Solve(text);

        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.True(milliseconds < 3000, $"{milliseconds} ms");
    }

    [Fact]
    public void ALongDecomposition_GoesOnWithIndexedLetters()
    {
        (OdeSolution solution, _) = Solve("x'''' + 2x''' + 3x'' + 2x' + x = t^10*e^(-t)*sin(t)");

        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.Contains(solution.Solution.Steps.SelectMany(step => step.Formulas).Select(UnicodeFormatter.Format), formula => formula.Contains("A₁", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("x'''''''' + 8x''''''' + 28x'''''' + 56x''''' + 70x'''' + 56x''' + 28x'' + 8x' + x = t^12*e^(-t)*sin(3t)", "stopień 34")]
    [InlineData("x'''' + 2x''' + 3x'' + 2x' + x = t^20*e^(-t)*sin(t)", "stopień 46")]
    public void AboveTheLimits_APolishMessage_Quickly(string text, string reason)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        var watch = Stopwatch.StartNew();

        Assert.False(OdeExplainer.TryExplain(task, DetailLevel.Normal, out _, out string? message));

        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.Contains("najwyżej 30", message, StringComparison.Ordinal);
        Assert.True(watch.ElapsedMilliseconds < 1000, $"{watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void TheLimits_AreCheckedOnTheTransform()
    {
        Assert.Null(OdeLimits.Check(Algebra.RationalFunction.One));
        Assert.Equal(30, OdeLimits.MaxDegree);
        Assert.Equal(40, OdeLimits.MaxTerms);
    }
}
