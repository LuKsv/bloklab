using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class WireObstacleTests
{
    [Fact]
    public void Route_BlockInTheWayOfStraightWire_DetoursAroundIt()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(8, -1), null, Orientation.Right))
            .AddElement(new OutputElement("y", "Y", new GridPoint(20, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("y"));

        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, diagram.Wires.Single());

        AssertClear(diagram, route);
        Assert.Equal(new GridPoint(3, 1), route[0]);
        Assert.Equal(new GridPoint(20, 1), route[^1]);
    }

    [Fact]
    public void Route_ZMiddleThroughBlock_ShiftsTheMiddle()
    {
        // The default Z turns at x = 10, inside G1; a turn at another x is enough.
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(8, 3), null, Orientation.Right))
            .AddElement(new OutputElement("y", "Y", new GridPoint(17, 6)))
            .Connect(PortRef.Out("u"), PortRef.In("y"));

        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, diagram.Wires.Single());

        AssertClear(diagram, route);
        Assert.Equal(4, route.Length);
    }

    [Fact]
    public void RouteAll_FeedbackTrackThroughBlock_MovesToAFreeLevel()
    {
        // The default track (y = 13) runs through the stray block K (y 11–15); the track has to move to a free level.
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 9)))
            .AddElement(new SumElement("s", "S1", new GridPoint(5, 9), [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("g", "G1", new GridPoint(9, 8), null, Orientation.Right))
            .AddElement(new BranchElement("p", "P1", new GridPoint(30, 10)))
            .AddElement(new OutputElement("y", "Y", new GridPoint(33, 9)))
            .AddElement(new BlockElement("k", "K", new GridPoint(20, 11), null, Orientation.Right))
            .Connect(PortRef.Out("u"), PortRef.In("s", 0))
            .Connect(PortRef.Out("s"), PortRef.In("g"))
            .Connect(PortRef.Out("g"), PortRef.In("p"))
            .Connect(PortRef.Out("p"), PortRef.In("y"))
            .Connect(PortRef.Out("p"), PortRef.In("s", 1));

        foreach (Wire wire in diagram.Wires)
        {
            AssertClear(diagram, WireRouter.Route(diagram, wire));
        }

        ImmutableArray<GridPoint> feedback = WireRouter.Route(diagram, diagram.Wires[^1]);
        Assert.True(feedback.Max(point => point.Y) > 13, string.Join(" ", feedback));
    }

    [Fact]
    public void Route_NoFreeRoute_StillReturnsARoute()
    {
        // The output sits inside a big block: nothing avoids it, but a route is still returned.
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(10, -50), null, Orientation.Up))
            .AddElement(new OutputElement("y", "Y", new GridPoint(11, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("y"));

        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, diagram.Wires.Single());

        Assert.True(route.Length >= 2);
        Assert.Equal(new GridPoint(3, 1), route[0]);
        Assert.Equal(new GridPoint(11, 1), route[^1]);
    }

    private static void AssertClear(Diagram diagram, ImmutableArray<GridPoint> route)
    {
        foreach (Element element in diagram.Elements.Where(element => element is not BranchElement))
        {
            GridRectangle bounds = new ElementGeometry(element).Bounds;
            Assert.All(route.Zip(route.Skip(1)), segment => Assert.False(
                RouteGeometry.SegmentCrossesInterior(segment.First, segment.Second, bounds),
                $"Odcinek {segment.First}–{segment.Second} przechodzi przez {element.Name}; trasa: {string.Join(" ", route)}"));
        }

        Assert.All(route.Zip(route.Skip(1)), pair => Assert.True(pair.First.X == pair.Second.X || pair.First.Y == pair.Second.Y));
    }
}
