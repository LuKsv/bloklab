using System.Diagnostics;
using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

[Trait("Category", "Perf")]
[Collection(PerfCollection.Name)]
public sealed class ReductionPerformanceTests(ITestOutputHelper output)
{
    private const int Runs = 3;

#if DEBUG
    private const int DebugSlack = 5;
#else
    private const int DebugSlack = 1;
#endif

    // Three stages in series, each with an inner and an outer loop that share elements (6 loops, 25 elements).
    private static string Script()
    {
        StringBuilder script = new("wejścia: U\nwyjścia: Y\nU -> S1\n");
        for (int stage = 1; stage <= 3; stage++)
        {
            int inner = 3 + stage;
            script.Append($"S{stage} -> G{(2 * stage) - 1} -> S{inner} -> G{2 * stage} -> P{stage}");
            script.Append(stage < 3 ? $" -> S{stage + 1}" : " -> G7 -> G8 -> Y");
            script.Append($"\nP{stage} -> H{(2 * stage) - 1} -> -S{inner}\nP{stage} -> H{2 * stage} -> -S{stage}\n");
        }

        return script.ToString();
    }

    [Fact]
    public void Solve_ThreeStagesOfInterlockedLoops_Under300Milliseconds()
    {
        Diagram diagram = BlokScriptParser.Parse(Script());
        Assert.Equal(25, diagram.Elements.Length);
        ReductionResult result = ReductionEngine.Solve(diagram, "U", "Y");
        TimeSpan best = TimeSpan.MaxValue;
        for (int run = 0; run < Runs; run++)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            result = ReductionEngine.Solve(diagram, "U", "Y");
            stopwatch.Stop();
            best = stopwatch.Elapsed < best ? stopwatch.Elapsed : best;
        }

        int limit = 300 * DebugSlack;
        output.WriteLine($"Best of {Runs}: {best.TotalMilliseconds:F1} ms (limit: {limit} ms), steps: {result.Steps.Length}.");
        Assert.True(result.IsComplete);
        Assert.True(best.TotalMilliseconds < limit, $"Reduction took {best.TotalMilliseconds:F1} ms; limit: {limit} ms.");
    }
}
