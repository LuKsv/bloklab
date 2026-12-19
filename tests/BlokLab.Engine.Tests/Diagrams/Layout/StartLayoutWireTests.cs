using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tests.Diagrams.Reduction;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>
/// The main drawing rule (D20) on the diagram as the editor first draws it: no wire lies on another wire, runs through an
/// element or along the edge of a block.
/// </summary>
public class StartLayoutWireTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    [Theory]
    [MemberData(nameof(Files))]
    public void TheStartLayout_HasNoWireOnAnotherWire_ThroughAnElement_OrAlongABlock(string file)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));

        Assert.Empty(StepWireOverlapTests.Problems(diagram, edges: true));
    }

    [Fact]
    public void AWire_DoesNotRunAlongTheEdgeOfABlock()
    {
        GridRectangle block = new(30, -2, 6, 4);

        Assert.True(RouteGeometry.SegmentRunsAlongEdge(new GridPoint(39, -2), new GridPoint(30, -2), block));
        Assert.True(RouteGeometry.SegmentRunsAlongEdge(new GridPoint(30, -2), new GridPoint(30, 14), block));
        Assert.False(RouteGeometry.SegmentRunsAlongEdge(new GridPoint(20, 0), new GridPoint(30, 0), block));
        Assert.False(RouteGeometry.SegmentRunsAlongEdge(new GridPoint(29, -2), new GridPoint(29, 14), block));
        Assert.False(RouteGeometry.SegmentRunsAlongEdge(new GridPoint(36, 2), new GridPoint(40, 2), block));
    }
}
