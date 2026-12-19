using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tests.Diagrams.Reduction;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>A wire alongside a block it does not connect keeps at least one cell of the grid (two units) from it (NAP-054).</summary>
public class BlockClearanceTests
{
    private const int Cell = 2;

    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    [Theory]
    [MemberData(nameof(Files))]
    public void WiresAlongsideBlocks_KeepACellFromThem(string file)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        List<string> problems = [];
        foreach (Wire wire in diagram.Wires)
        {
            ImmutableArray<GridPoint> route = routes[wire.Id];
            foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Id != wire.From.ElementId && block.Id != wire.To.ElementId))
            {
                GridRectangle bounds = new ElementGeometry(block).Bounds;
                if (Enumerable.Range(0, route.Length - 1).Any(index => RouteGeometry.SegmentRunsNearEdge(route[index], route[index + 1], bounds, Cell)))
                {
                    problems.Add($"{wire.Id} alongside {block.Name}");
                }
            }
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void AWireOneUnitUnderABlock_IsTooClose_TwoUnitsAreEnough()
    {
        GridRectangle block = new(10, -2, 6, 4);

        Assert.True(RouteGeometry.SegmentRunsNearEdge(new GridPoint(5, 3), new GridPoint(20, 3), block, Cell));
        Assert.False(RouteGeometry.SegmentRunsNearEdge(new GridPoint(5, 4), new GridPoint(20, 4), block, Cell));
        Assert.True(RouteGeometry.SegmentRunsNearEdge(new GridPoint(17, -5), new GridPoint(17, 5), block, Cell));
        Assert.False(RouteGeometry.SegmentRunsNearEdge(new GridPoint(5, 3), new GridPoint(9, 3), block, Cell));
    }
}
