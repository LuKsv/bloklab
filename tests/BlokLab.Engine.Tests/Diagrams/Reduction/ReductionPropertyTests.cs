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
        for (int index = 0; index < 300; index++)
        {
            int blockCount = 1 + random.Next(6);
            int loopCount = random.Next(blockCount + 1);
            int interlockingLoopCount = random.Next(loopCount + 1);
            int diagramSeed = random.Next();
            RandomDiagramOptions options = new(blockCount, loopCount, interlockingLoopCount);
            Diagram diagram = new RandomDiagramGenerator(diagramSeed, options).Generate();

            try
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
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Seed {Seed}, seed schematu {diagramSeed}, diagram {index}, opcje {options}:\n{BlokScriptPrinter.Print(diagram)}",
                    exception);
            }
        }
    }
}
