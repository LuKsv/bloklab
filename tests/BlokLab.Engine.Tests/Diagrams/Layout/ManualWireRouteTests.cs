using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>Manual routing (LAY-011): points set by the user are kept and the route is recalculated through them.</summary>
public class ManualWireRouteTests
{
    private static Diagram Simple() =>
        BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n@U 0,0\n@G1 10,-1\n@Y 30,0\n");

    private static Wire WireFrom(Diagram diagram, string name) =>
        diagram.Wires.Single(wire => diagram.Elements.Single(element => element.Id == wire.From.ElementId).Name == name);

    private static bool IsOrthogonal(ImmutableArray<GridPoint> route) =>
        route.Zip(route.Skip(1)).All(segment => segment.First.X == segment.Second.X || segment.First.Y == segment.Second.Y);

    [Fact]
    public void Waypoints_AreOnTheRoute_BetweenTheTwoPorts()
    {
        Diagram diagram = Simple();
        Wire wire = WireFrom(diagram, "G1");
        Diagram manual = diagram.WithWaypoints(wire.Id, [new GridPoint(20, 8), new GridPoint(26, 8)]);
        Wire manualWire = manual.Wires.Single(item => item.Id == wire.Id);

        ImmutableArray<GridPoint> route = WireRouter.Route(manual, manualWire);

        Assert.Contains(new GridPoint(20, 8), route);
        Assert.Contains(new GridPoint(26, 8), route);
        Assert.True(IsOrthogonal(route));
        ElementGeometry from = new(manual.Elements.Single(element => element.Id == wire.From.ElementId));
        ElementGeometry to = new(manual.Elements.Single(element => element.Id == wire.To.ElementId));
        Assert.Equal(from.PortPosition(wire.From), route[0]);
        Assert.Equal(to.PortPosition(wire.To), route[^1]);
    }

    [Fact]
    public void MovingAnEnd_KeepsTheWaypoints_AndTheRouteFollowsThePort()
    {
        Diagram diagram = Simple();
        Wire wire = WireFrom(diagram, "G1");
        Diagram manual = diagram.WithWaypoints(wire.Id, [new GridPoint(20, 8)]);
        string outputId = wire.To.ElementId;

        Diagram moved = manual.MoveElement(outputId, new GridPoint(34, 4));
        Wire movedWire = moved.Wires.Single(item => item.Id == wire.Id);
        ImmutableArray<GridPoint> route = WireRouter.Route(moved, movedWire);

        Assert.Equal([new GridPoint(20, 8)], movedWire.Waypoints);
        Assert.Contains(new GridPoint(20, 8), route);
        Assert.True(IsOrthogonal(route));
        Assert.Equal(new ElementGeometry(moved.Elements.Single(element => element.Id == outputId)).PortPosition(wire.To), route[^1]);
    }

    [Fact]
    public void ManualRoute_IsNotChanged_EvenWhenItCrossesAnElement()
    {
        Diagram diagram = Simple();
        Wire wire = WireFrom(diagram, "U");
        // The last leg goes through G1: the automatic router would avoid it, a route chosen by the user stays.
        Diagram manual = diagram.WithWaypoints(wire.Id, [new GridPoint(6, 6), new GridPoint(12, 6)]);

        ImmutableArray<GridPoint> route = WireRouter.Route(manual, manual.Wires.Single(item => item.Id == wire.Id));

        Assert.Contains(new GridPoint(6, 6), route);
        Assert.Contains(new GridPoint(12, 6), route);
        Assert.Contains(new GridPoint(12, 1), route);
    }

    [Fact]
    public void RouteAll_UsesTheWaypointsToo()
    {
        Diagram diagram = Simple();
        Wire wire = WireFrom(diagram, "G1");
        Diagram manual = diagram.WithWaypoints(wire.Id, [new GridPoint(20, 8)]);

        Assert.Contains(new GridPoint(20, 8), WireRouter.RouteAll(manual)[wire.Id]);
    }

    [Fact]
    public void EmptyWaypoints_GiveTheAutomaticRouteBack()
    {
        Diagram diagram = Simple();
        Wire wire = WireFrom(diagram, "G1");
        ImmutableArray<GridPoint> automatic = WireRouter.Route(diagram, wire);

        Diagram cleared = diagram.WithWaypoints(wire.Id, [new GridPoint(20, 8)]).WithWaypoints(wire.Id, []);

        Assert.Equal(automatic, WireRouter.Route(cleared, cleared.Wires.Single(item => item.Id == wire.Id)));
    }

    [Fact]
    public void WithWaypoints_UnknownWire_ThrowsInPolish_AndJsonKeepsThePoints()
    {
        Diagram diagram = Simple();
        DiagramException error = Assert.Throws<DiagramException>(() => diagram.WithWaypoints("nie-ma", []));
        Assert.Contains("Nie znaleziono przewodu", error.Message, StringComparison.Ordinal);

        Wire wire = WireFrom(diagram, "G1");
        Diagram manual = diagram.WithWaypoints(wire.Id, [new GridPoint(20, 8)]);
        Diagram back = DiagramJson.Deserialize(DiagramJson.Serialize(manual));

        Assert.Equal([new GridPoint(20, 8)], back.Wires.Single(item => item.Id == wire.Id).Waypoints);
    }
}
