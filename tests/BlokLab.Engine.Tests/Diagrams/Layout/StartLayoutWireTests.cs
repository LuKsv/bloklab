using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tests.Diagrams.Reduction;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>
/// The main drawing rule (D20) on the diagram as the editor first draws it: no wire lies on another wire, runs through an
/// element, along the edge of a block or through the name written above a block.
/// </summary>
public class StartLayoutWireTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    [Theory]
    [MemberData(nameof(Files))]
    public void TheStartLayout_HasNoWireOnAnotherWire_ThroughAnElement_AlongABlock_OrThroughAName(string file)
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

    [Fact]
    public void TheNameOfABlockWithAValue_StandsAboveIt_AndAWireThereCrossesIt()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> [2] -> K -> Y\n"));
        ElementGeometry numeric = new(diagram.Elements.OfType<BlockElement>().Single(block => block.Value is not null));
        ElementGeometry plain = new(diagram.FindByName("K")!);

        Assert.Null(plain.NameBounds);
        GridRectangle name = numeric.NameBounds!.Value;
        Assert.Equal(numeric.Bounds.Y, name.Bottom);
        Assert.True(RouteGeometry.SegmentCrossesInterior(new GridPoint(numeric.Bounds.X - 4, numeric.Bounds.Y - 1), new GridPoint(numeric.Bounds.Right + 4, numeric.Bounds.Y - 1), name));
        Assert.False(RouteGeometry.SegmentCrossesInterior(new GridPoint(numeric.Bounds.X - 4, numeric.Bounds.Y - 2), new GridPoint(numeric.Bounds.Right + 4, numeric.Bounds.Y - 2), name));
    }
}
