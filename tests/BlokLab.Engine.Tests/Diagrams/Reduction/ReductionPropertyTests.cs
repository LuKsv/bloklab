using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionPropertyTests
{
    [Fact]
    public void ThreeHundredRandomDiagrams_FinishKeepEveryStepAndAgreeWithMason()
    {
        const int Seed = 20261209;
        Random random = new(Seed);
        (int Index, int DiagramSeed, RandomDiagramOptions Options)[] cases = new (int, int, RandomDiagramOptions)[300];
        for (int index = 0; index < cases.Length; index++)
        {
            int blockCount = 1 + random.Next(6);
            int loopCount = random.Next(blockCount + 1);
            int interlockingLoopCount = random.Next(loopCount + 1);
            cases[index] = (index, random.Next(), new RandomDiagramOptions(blockCount, loopCount, interlockingLoopCount));
        }

        // The cases are independent, so they run in parallel; the failure with the lowest index is reported.
        System.Collections.Concurrent.ConcurrentBag<(int Index, Exception Error)> failures = [];
        Parallel.ForEach(cases, item =>
        {
            Diagram diagram = new RandomDiagramGenerator(item.DiagramSeed, item.Options).Generate();
            try
            {
                Check(diagram);
            }
            catch (Exception exception)
            {
                failures.Add((item.Index, new InvalidOperationException(
                    $"Seed {Seed}, seed schematu {item.DiagramSeed}, diagram {item.Index}, opcje {item.Options}:\n{BlokScriptPrinter.Print(diagram)}",
                    exception)));
            }
        });

        if (!failures.IsEmpty)
        {
            throw failures.OrderBy(failure => failure.Index).First().Error;
        }
    }

    private static void Check(Diagram diagram)
    {
        foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
        {
            ReductionResult result = ReductionEngine.Solve(diagram, mason.InputName, mason.OutputName, new ReductionOptions { ExactCheck = true, TimeLimitMilliseconds = 300 });

            foreach (ReductionStep step in result.Steps.Where(s => s.RuleId != "mason-fallback"))
            {
                Assert.Equal(step.Before.TransferFunction(mason.InputName, mason.OutputName), step.After.TransferFunction(mason.InputName, mason.OutputName));
            }

            // Either the reduction finished, or the Mason fallback with a message was used.
            Assert.True(result.IsComplete || result.UsedMasonFallback);
            if (result.IsComplete)
            {
                Assert.Equal(mason.Result, result.Transfer);
            }
        }
    }
}
