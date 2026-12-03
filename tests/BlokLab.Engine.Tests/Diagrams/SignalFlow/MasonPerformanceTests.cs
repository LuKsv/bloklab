using System.Diagnostics;
using System.Text;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

[Trait("Category", "Perf")]
[Collection(PerfCollection.Name)]
public sealed class MasonPerformanceTests(ITestOutputHelper output)
{
    private const int Runs = 3;

#if DEBUG
    private const int DebugSlack = 5;
#else
    private const int DebugSlack = 1;
#endif

    [Fact]
    public void Solve_TwelveLoopsAndFourPaths_Under200Milliseconds()
    {
        string source = CreateDiagramScript(loopCount: 12, pathCount: 4);
        var diagram = BlokScriptParser.Parse(source);
        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");
        TimeSpan best = TimeSpan.MaxValue;
        for (int run = 0; run < Runs; run++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            result = MasonSolver.Solve(diagram, "U", "Y");
            stopwatch.Stop();
            if (stopwatch.Elapsed < best)
            {
                best = stopwatch.Elapsed;
            }
        }

        Assert.Equal(12, result.Loops.Length);
        Assert.Equal(4, result.Paths.Length);
        int limitMilliseconds = 200 * DebugSlack;
        output.WriteLine($"Best of {Runs}: {best.TotalMilliseconds:F1} ms (limit: {limitMilliseconds} ms).");
        Assert.True(best.TotalMilliseconds < limitMilliseconds,
            $"Mason took {best.TotalMilliseconds:F1} ms for a diagram with 12 loops and 4 paths; limit: {limitMilliseconds} ms.");
    }

    private static string CreateDiagramScript(int loopCount, int pathCount)
    {
        StringBuilder script = new();
        script.AppendLine("wejścia: U");
        script.AppendLine("wyjścia: Y");
        script.AppendLine("sumatory: S1, S2");
        script.Append("blocks: ");
        script.AppendJoin(", ", Enumerable.Range(1, loopCount).Select(index => $"H{index}")
            .Concat(Enumerable.Range(1, pathCount).Select(index => $"G{index}")));
        script.AppendLine();
        script.AppendLine("U -> +S1");
        for (int index = 1; index <= loopCount; index++)
        {
            script.AppendLine($"S1 -> H{index} -> -S1");
        }

        for (int index = 1; index <= pathCount; index++)
        {
            script.AppendLine($"S1 -> G{index} -> +S2");
        }

        script.AppendLine("S2 -> Y");
        return script.ToString();
    }
}
