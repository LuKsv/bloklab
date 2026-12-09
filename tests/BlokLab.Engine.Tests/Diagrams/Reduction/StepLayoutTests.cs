using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>After every step of every example the diagram is readable: no element overlaps another (RED-020).</summary>
public class StepLayoutTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryStep_LeavesNoOverlappingElements(string file)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));

        foreach (DiagramExpectation pair in diagram.Expectations)
        {
            ReductionResult result = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName);

            foreach (ReductionStep step in result.Steps)
            {
                Diagram after = step.After.Diagram;
                Assert.True(ReferenceEquals(after, Tidy.Resolve(after)), $"{file} {pair.OutputName}/{pair.InputName}: {step.RuleId}");
            }
        }
    }

    [Fact]
    public void NewBlock_StandsWhereTheFirstReplacedOneStood()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n"));
        GridPoint first = diagram.FindByName("G1")!.Position;

        ReductionStep step = new SeriesRule().Apply(ReductionState.Start(diagram), new RuleMatch("series", [diagram.FindByName("G1")!.Id, diagram.FindByName("G2")!.Id]));

        Assert.Equal(first, step.After.Diagram.FindByName("G_z1")!.Position);
    }
}
