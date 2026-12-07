using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class WireRouterTests
{
    [Fact]
    public void Route_EightTypicalGeometries_UsesExpectedOrthogonalPoints()
    {
        (Diagram Diagram, Wire Wire, ImmutableArray<GridPoint> Expected)[] cases =
        [
            CreateCase(
                new InputElement("source", "U", new GridPoint(0, 0)),
                new OutputElement("target", "Y", new GridPoint(6, 0)),
                0,
                [new(3, 1), new(6, 1)]),
            CreateCase(
                new SumElement("source", "S1", new GridPoint(0, 0), [new(Sign.Plus, Side.Left)], Orientation.Down),
                new SumElement("target", "S2", new GridPoint(0, 4), [new(Sign.Plus, Side.Top)], Orientation.Right),
                0,
                [new(1, 2), new(1, 4)]),
            CreateCase(
                new InputElement("source", "U", new GridPoint(0, 0)),
                new OutputElement("target", "Y", new GridPoint(6, 4)),
                0,
                [new(3, 1), new(4, 1), new(4, 5), new(6, 5)]),
            CreateCase(
                new InputElement("source", "U", new GridPoint(6, 0)),
                new OutputElement("target", "Y", new GridPoint(0, 4)),
                0,
                // The output is behind the input: going straight left would cross U, so the wire detours below (LAY-004).
                [new(9, 1), new(11, 1), new(11, 7), new(-2, 7), new(-2, 5), new(0, 5)]),
            CreateCase(
                new SumElement("source", "S1", new GridPoint(0, 0), [new(Sign.Plus, Side.Left)], Orientation.Down),
                new OutputElement("target", "Y", new GridPoint(5, 4)),
                0,
                [new(1, 2), new(1, 5), new(5, 5)]),
            CreateCase(
                new InputElement("source", "U", new GridPoint(0, 0)),
                new SumElement("target", "S1", new GridPoint(5, 3), [new(Sign.Plus, Side.Top)], Orientation.Right),
                0,
                [new(3, 1), new(6, 1), new(6, 3)]),
            CreateCase(
                new BranchElement("source", "P1", new GridPoint(10, 0)),
                new SumElement("target", "S1", new GridPoint(3, 4), [new(Sign.Minus, Side.Top)], Orientation.Right),
                0,
                [new(10, 0), new(10, 2), new(4, 2), new(4, 4)]),
            CreateCase(
                new BranchElement("source", "P1", new GridPoint(10, 0)),
                new SumElement("target", "S1", new GridPoint(3, 2), [new(Sign.Minus, Side.Left)], Orientation.Right),
                0,
                [new(10, 0), new(10, 5), new(1, 5), new(1, 3), new(3, 3)]),
        ];

        foreach ((Diagram diagram, Wire wire, ImmutableArray<GridPoint> expected) in cases)
        {
            ImmutableArray<GridPoint> route = WireRouter.Route(diagram, wire);

            Assert.Equal(expected, route);
            Assert.All(route.Zip(route.Skip(1)), pair => Assert.True(
                pair.First.X == pair.Second.X || pair.First.Y == pair.Second.Y,
                $"Odcinek {pair.First}–{pair.Second} nie jest poziomy ani pionowy."));
        }
    }

    [Fact]
    public void Route_FeedbackFromReversedBlock_ExitsLeftAndAvoidsSourceBounds()
    {
        BlockElement reversedBlock = new("feedback", "H1", new GridPoint(10, 2), null, Orientation.Left);
        SumElement sum = new("sum", "S1", new GridPoint(2, 2), [new(Sign.Minus, Side.Left)], Orientation.Right);
        Diagram diagram = Diagram.Empty.AddElement(reversedBlock).AddElement(sum)
            .Connect(PortRef.Out(reversedBlock.Id), PortRef.In(sum.Id));
        Wire wire = Assert.Single(diagram.Wires);

        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, wire);

        Assert.Equal(
            [new GridPoint(10, 4), new GridPoint(8, 4), new GridPoint(8, 6), new GridPoint(0, 6), new GridPoint(0, 3), new GridPoint(2, 3)],
            route);
        Assert.All(route.Zip(route.Skip(1)), segment => Assert.False(
            SegmentIntersectsInterior(segment.First, segment.Second, new ElementGeometry(reversedBlock).Bounds),
            $"Odcinek {segment.First}–{segment.Second} przechodzi przez blok H1."));
    }

    private static (Diagram Diagram, Wire Wire, ImmutableArray<GridPoint> Expected) CreateCase(
        Element source,
        Element destination,
        int destinationInput,
        GridPoint[] expected)
    {
        Diagram diagram = Diagram.Empty.AddElement(source).AddElement(destination);
        diagram = diagram.Connect(PortRef.Out(source.Id), PortRef.In(destination.Id, destinationInput));
        Wire wire = Assert.Single(diagram.Wires);
        return (diagram, wire, [.. expected]);
    }

    private static bool SegmentIntersectsInterior(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        if (start.Y == end.Y)
        {
            return start.Y > bounds.Y && start.Y < bounds.Bottom
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        return start.X > bounds.X && start.X < bounds.Right
            && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
    }
}
