using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class WireBranchingTests
{
    [Fact]
    public void FindClosestBranchPoint_OnHorizontalWire_ProjectsAndSplitsSharedPath()
    {
        (Diagram diagram, Wire wire) = CreateWire(
            new InputElement("source", "U", new GridPoint(0, 0)),
            new OutputElement("target", "Y", new GridPoint(10, 0)));

        WireBranchRoute result = WireBranching.FindClosestBranchPoint(diagram, wire, new GridPoint(6, 4));

        Assert.Equal(new GridPoint(6, 1), result.Position);
        Assert.Equal([new GridPoint(3, 1), new GridPoint(6, 1)], result.SharedPath);
        Assert.Equal([new GridPoint(6, 1), new GridPoint(10, 1)], result.RemainingPath);
    }

    [Fact]
    public void FindClosestBranchPoint_OnVerticalWire_ProjectsAndSplitsSharedPath()
    {
        (Diagram diagram, Wire wire) = CreateWire(
            new SumElement("source", "S1", new GridPoint(0, 0), [new(Sign.Plus, Side.Left)], Orientation.Down),
            new SumElement("target", "S2", new GridPoint(0, 4), [new(Sign.Plus, Side.Top)], Orientation.Right));

        WireBranchRoute result = WireBranching.FindClosestBranchPoint(diagram, wire, new GridPoint(-2, 3));

        Assert.Equal(new GridPoint(1, 3), result.Position);
        Assert.Equal([new GridPoint(1, 2), new GridPoint(1, 3)], result.SharedPath);
        Assert.Equal([new GridPoint(1, 3), new GridPoint(1, 4)], result.RemainingPath);
    }

    [Fact]
    public void FindClosestBranchPoint_OnZRoute_UsesNearestLegAndPreservesBothSides()
    {
        (Diagram diagram, Wire wire) = CreateWire(
            new InputElement("source", "U", new GridPoint(0, 0)),
            new OutputElement("target", "Y", new GridPoint(6, 4)));

        WireBranchRoute result = WireBranching.FindClosestBranchPoint(diagram, wire, new GridPoint(4, 3));

        Assert.Equal(new GridPoint(4, 3), result.Position);
        Assert.Equal([new GridPoint(3, 1), new GridPoint(4, 1), new GridPoint(4, 3)], result.SharedPath);
        Assert.Equal([new GridPoint(4, 3), new GridPoint(4, 5), new GridPoint(6, 5)], result.RemainingPath);
    }

    [Fact]
    public void FindClosestBranchPoint_EquidistantLegs_PrefersEarlierRouteSegment()
    {
        (Diagram diagram, Wire wire) = CreateWire(
            new InputElement("source", "U", new GridPoint(0, 0)),
            new OutputElement("target", "Y", new GridPoint(6, 4)));

        WireBranchRoute result = WireBranching.FindClosestBranchPoint(diagram, wire, new GridPoint(5, 0));

        Assert.Equal(new GridPoint(4, 1), result.Position);
        Assert.Equal([new GridPoint(3, 1), new GridPoint(4, 1)], result.SharedPath);
        Assert.Equal([new GridPoint(4, 1), new GridPoint(4, 5), new GridPoint(6, 5)], result.RemainingPath);
    }

    [Fact]
    public void FindClosestBranchPoint_UsesStableGridCoordinatesAcrossIntegerRange()
    {
        (Diagram diagram, Wire wire) = CreateWire(
            new InputElement("source", "U", new GridPoint(int.MinValue, int.MinValue)),
            new OutputElement("target", "Y", new GridPoint(int.MaxValue - 3, int.MinValue)));

        WireBranchRoute result = WireBranching.FindClosestBranchPoint(diagram, wire, new GridPoint(int.MaxValue, int.MinValue));

        Assert.Equal(new GridPoint(int.MaxValue - 3, int.MinValue + 1), result.Position);
        Assert.Equal(result.Position, result.SharedPath[^1]);
        Assert.Equal(result.Position, result.RemainingPath[0]);
    }

    private static (Diagram Diagram, Wire Wire) CreateWire(Element source, Element destination)
    {
        Diagram diagram = Diagram.Empty.AddElement(source).AddElement(destination);
        diagram = diagram.Connect(PortRef.Out(source.Id), PortRef.In(destination.Id));
        return (diagram, Assert.Single(diagram.Wires));
    }
}
