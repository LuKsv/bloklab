using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

public class StepHintTests
{
    [Fact]
    public void TwoBlocksInSeries_HintIsTheSeriesRuleOnThoseBlocks()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");

        ReductionStep step = StepHint.Next(diagram, "U", "Y")!;

        Assert.Equal("series", step.RuleId);
        Assert.Equal(["G1", "G2"], step.ElementIds.Select(id => diagram.Elements.First(e => e.Id == id).Name));
        Assert.False(string.IsNullOrWhiteSpace(step.Description.ToPlainText()));
    }

    [Fact]
    public void SingleBlock_HasNothingLeftToDo()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");

        Assert.Null(StepHint.Next(diagram, "U", "Y"));
    }

    [Fact]
    public void TwoInputs_PreparationStepsAreSkipped()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U, Z\nwyjścia: Y\nU -> G1 -> S1 -> G2 -> Y\nZ -> S1\n");

        ReductionStep? step = StepHint.Next(diagram, "U", "Y");

        Assert.NotNull(step);
        Assert.NotEqual("superposition", step!.RuleId);
    }
}
