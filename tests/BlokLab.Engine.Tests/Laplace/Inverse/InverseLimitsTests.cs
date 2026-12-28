using System.Diagnostics;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>The limits of the inverse transform (LTR-024): inside them under 200 ms, above them a Polish reason.</summary>
public sealed class InverseLimitsTests
{
    private static SFunctionTask Task(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), error?.Message);
        return task;
    }

    // The best of three runs: other tests running at the same time only make a run slower.
    private static long Best(Func<bool> run) => Enumerable.Range(0, 3).Min(_ =>
    {
        var watch = Stopwatch.StartNew();
        Assert.True(run());
        return watch.ElapsedMilliseconds;
    });

    private static string Product(int count) => "1/(" + string.Join("*", Enumerable.Range(1, count).Select(k => $"(s+{k})")) + ")";

    [Theory]
    [InlineData(12)]
    [InlineData(8)]
    public void TwelvePoles_AreSolvedQuickly(int count)
    {
        SFunctionTask task = Task(Product(count));
        Assert.True(OriginalExplainer.TryExplain(task, out _, out string? warmUp), warmUp);

        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        long best = Best(() => OriginalExplainer.TryExplain(task, out _, out _));

        Assert.NotEmpty(solution.VerifiedBy);
        Assert.True(best < 200, $"{best} ms");
    }

    [Fact]
    public void ASixfoldPole_IsSolvedQuickly()
    {
        SFunctionTask task = Task("1/(s+1)^6");
        Assert.True(OriginalExplainer.TryExplain(task, out _, out _));

        long best = Best(() => OriginalExplainer.TryExplain(task, out _, out _));
        Assert.True(best < 200, $"{best} ms");
    }

    [Theory]
    [InlineData("1/(s+1)^7", "7-krotny")]
    [InlineData("1/(s^13+1)", "stopień 13")]
    public void AboveTheLimits_APolishReason(string text, string fragment)
    {
        Assert.False(OriginalExplainer.TryExplain(Task(text), out _, out string? message));

        Assert.Contains(fragment, message, StringComparison.Ordinal);
    }

    [Fact]
    public void TooManyTerms_APolishReason()
    {
        string sum = string.Join("+", Enumerable.Range(0, 31).Select(k => $"s^{k}"));

        Assert.Contains("składników", InverseLimits.Check(Task($"({sum})/(s+1)").Function), StringComparison.Ordinal);
        Assert.Null(InverseLimits.Check(Task("1/(s+1)^6").Function));
    }
}
