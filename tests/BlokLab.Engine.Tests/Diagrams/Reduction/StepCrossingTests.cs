using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>Drawing rule: wires should not cross in the steps; a few unavoidable crossings are tolerated.</summary>
public class StepCrossingTests(ITestOutputHelper output)
{
    // A crossing at a right angle is better than a route round the whole diagram several times as long (NAP-051):
    // the steps of 14, 23 and 25 have such crossings instead of detours.
    private const int Allowed = 6;

    [Fact]
    public void Steps_OfAllExamples_HaveAlmostNoCrossings()
    {
        int total = 0;
        foreach (TheoryDataRow<string> row in ExampleReductionTests.Files())
        {
            string file = row.Data;
            Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));
            foreach (DiagramExpectation pair in diagram.Expectations)
            {
                int number = 0;
                foreach (ReductionStep step in ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ClearerLayout = true }).Steps)
                {
                    number++;
                    int crossings = CrossingFreeLayout.CountCrossings(step.After.Diagram);
                    if (crossings > 0)
                    {
                        output.WriteLine($"{file} {pair.OutputName}/{pair.InputName} step {number} {step.RuleId}: {crossings}");
                        total += crossings;
                    }
                }
            }
        }

        Assert.True(total <= Allowed, $"{total} crossings");
    }
}
