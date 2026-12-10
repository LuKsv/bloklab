using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public class WireLabelPlacerTests
{
    private static Wire Labelled(string? label) => new("w1", PortRef.Out("e1"), PortRef.In("e2"), [], label);

    private static ImmutableArray<GridPoint> Route(params (int X, int Y)[] points) => [.. points.Select(point => new GridPoint(point.X, point.Y))];

    private static Diagram WithBlocks(params (int X, int Y)[] positions)
    {
        Diagram diagram = Diagram.Empty;
        for (int i = 0; i < positions.Length; i++)
        {
            diagram = diagram.AddElement(new BlockElement(string.Empty, $"G{i + 1}", new GridPoint(positions[i].X, positions[i].Y), null, Orientation.Right));
        }

        return diagram;
    }

    [Fact]
    public void FreeSegment_LabelStandsAboveTheMiddle()
    {
        WireLabelPlacement? placement = WireLabelPlacer.Place(Diagram.Empty, Labelled("E"), Route((0, 10), (20, 10)));

        Assert.NotNull(placement);
        Assert.True(placement.Value.Above);
        Assert.Equal(new GridPoint(10, 10), placement.Value.Center);
        Assert.Equal(new GridRectangle(9, 9, 2, 1), placement.Value.Bounds);
    }

    [Fact]
    public void LongestHorizontalSegment_IsChosen()
    {
        WireLabelPlacement? placement = WireLabelPlacer.Place(Diagram.Empty, Labelled("X1"), Route((0, 2), (6, 2), (6, 8), (30, 8), (30, 4)));

        Assert.Equal(8, placement!.Value.Center.Y);
        Assert.Equal(18, placement.Value.Center.X);
    }

    [Fact]
    public void LabelWidth_GrowsWithTheText_ButIsAtLeastTwo()
    {
        Assert.Equal(2, WireLabelPlacer.LabelWidth("E"));
        Assert.Equal(5, WireLabelPlacer.LabelWidth("Y_ref"));
    }

    [Fact]
    public void AboveTaken_LabelGoesBelow()
    {
        // A block over the middle of the segment: its bottom edge is at y = 6, the segment runs at y = 6.
        Diagram diagram = WithBlocks((8, 2));

        WireLabelPlacement? placement = WireLabelPlacer.Place(diagram, Labelled("E"), Route((0, 6), (20, 6)));

        Assert.False(placement!.Value.Above);
        Assert.Equal(new GridRectangle(9, 6, 2, 1), placement.Value.Bounds);
    }

    [Fact]
    public void BothSidesTaken_LabelMovesAlongTheSegment()
    {
        Diagram diagram = WithBlocks((8, 2), (8, 6));

        WireLabelPlacement? placement = WireLabelPlacer.Place(diagram, Labelled("E"), Route((0, 6), (20, 6)));

        Assert.Equal(7, placement!.Value.Center.X);
        Assert.True(placement.Value.Above);
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>())
        {
            GridRectangle box = new ElementGeometry(block).Bounds;
            GridRectangle label = placement.Value.Bounds;
            Assert.False(label.X < box.Right && box.X < label.Right && label.Y < box.Bottom && box.Y < label.Bottom);
        }
    }

    [Fact]
    public void NoRoom_OrNoHorizontalSegment_OrNoLabel_GivesNull()
    {
        Assert.Null(WireLabelPlacer.Place(Diagram.Empty, Labelled("E"), Route((5, 0), (5, 12))));
        Assert.Null(WireLabelPlacer.Place(Diagram.Empty, Labelled(null), Route((0, 0), (10, 0))));
        Assert.Null(WireLabelPlacer.Place(Diagram.Empty, Labelled(""), Route((0, 0), (10, 0))));
        Assert.Null(WireLabelPlacer.Place(Diagram.Empty, Labelled("Y_long_name"), Route((0, 0), (4, 0))));
    }

    [Fact]
    public void RealWire_LabelNeverCoversAnElement_InAnExample()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n@U 0,0\n@S1 5,0\n@G1 10,-1\n@P1 18,1\n@Y 22,0\n");
        Diagram labelled = diagram;
        Wire wire = diagram.Wires.First(item => diagram.Elements.First(element => element.Id == item.From.ElementId).Name == "G1") with { Label = "E" };

        WireLabelPlacement? placement = WireLabelPlacer.Place(labelled, wire, WireRouter.Route(labelled, wire));

        Assert.NotNull(placement);
        foreach (Element element in labelled.Elements.Where(element => element is not BranchElement))
        {
            GridRectangle box = new ElementGeometry(element).Bounds;
            GridRectangle label = placement.Value.Bounds;
            Assert.False(label.X < box.Right && box.X < label.Right && label.Y < box.Bottom && box.Y < label.Bottom, element.Name);
        }
    }
}
