using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing.Tests;

/// <summary>Loose wire ends, the route of a wire being pulled and tidy placement (the mechanics of putting blocks down).</summary>
public sealed class LooseEndTests
{
    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private static Element Named(Diagram diagram, string name) => diagram.Elements.Single(e => e.Name == name);

    [Fact]
    public void FreePorts_GetALooseEndStickingOutOfTheirSide_ConnectedOnesDoNot()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right));
        diagram = diagram.AddElement(new SumElement(string.Empty, "S1", new GridPoint(20, 1), [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right));
        Element g1 = Named(diagram, "G1");
        Element s1 = Named(diagram, "S1");
        diagram = diagram.Connect(PortRef.Out(g1.Id), PortRef.In(s1.Id));

        PortStub[] stubs = [.. PortStub.OfDiagram(diagram)];

        Assert.DoesNotContain(stubs, stub => stub.Port == PortRef.Out(g1.Id));
        PortStub input = Assert.Single(stubs, stub => stub.Port == PortRef.In(g1.Id));
        Assert.Equal(new GridPoint(0, 2), input.Start);
        Assert.Equal(new GridPoint(-PortStub.Length, 2), input.End);
        PortStub bottom = Assert.Single(stubs, stub => stub.Port == PortRef.In(s1.Id, 1));
        Assert.Equal(Side.Bottom, bottom.Side);
        Assert.Equal(bottom.Start.Y + PortStub.Length, bottom.End.Y);
        PortStub output = Assert.Single(stubs, stub => stub.Port == PortRef.Out(s1.Id));
        Assert.Equal(output.Start.X + PortStub.Length, output.End.X);
    }

    [Fact]
    public void ElementOutsideTheDiagram_HasAllItsPortsFree_AndABranchPointHasNoEnds()
    {
        Element ghost = new BlockElement("preview", "G1", new GridPoint(0, 0), null, Orientation.Right);

        Assert.Equal(2, PortStub.OfElement(Diagram.Empty, ghost).Length);
        Assert.Empty(PortStub.OfElement(Diagram.Empty, new BranchElement("p", "P1", new GridPoint(0, 0))));
    }

    [Fact]
    public void DraftToTheMouse_LeavesStraightOutOfThePort_AndHasOnlyRightAngles()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right));
        Element g1 = Named(diagram, "G1");

        var route = ConnectionDraft.FromPort(diagram, PortRef.Out(g1.Id), new GridPoint(20, 10), snapped: null);

        Assert.Equal(new GridPoint(6, 2), route[0]);
        Assert.Equal(new GridPoint(20, 10), route[^1]);
        Assert.Equal(route[0].Y, route[1].Y);
        for (int i = 1; i < route.Length; i++)
        {
            Assert.True(route[i - 1].X == route[i].X || route[i - 1].Y == route[i].Y);
        }
    }

    [Fact]
    public void DraftToTheLeftOfTheOutput_StillLeavesToTheRightFirst()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right));
        Element g1 = Named(diagram, "G1");

        var route = ConnectionDraft.FromPort(diagram, PortRef.Out(g1.Id), new GridPoint(-10, 8), snapped: null);

        Assert.True(route[1].X > route[0].X);
    }

    [Fact]
    public void DraftHeldOverAPort_IsTheRouteOfTheFinishedWire()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        Element g1 = Named(diagram, "G1");
        Element y = Named(diagram, "Y");
        diagram = diagram.Disconnect(diagram.Wires.Single(w => w.To.ElementId == y.Id).Id);

        var draft = ConnectionDraft.FromPort(diagram, PortRef.Out(g1.Id), new GridPoint(0, 0), snapped: PortRef.In(y.Id));
        diagram = diagram.Connect(PortRef.Out(g1.Id), PortRef.In(y.Id));

        Assert.Equal(WireRouter.Route(diagram, diagram.Wires.Single(w => w.To.ElementId == y.Id)), draft);
    }

    [Fact]
    public void DraftFromAnInput_RunsOutOfItsLeftSide()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right));
        Element g1 = Named(diagram, "G1");

        var route = ConnectionDraft.FromPort(diagram, PortRef.In(g1.Id), new GridPoint(-12, 8), snapped: null);

        Assert.Equal(new GridPoint(0, 2), route[0]);
        Assert.True(route[1].X < route[0].X);
        Assert.Equal(new GridPoint(-12, 8), route[^1]);
    }

    [Fact]
    public void FirstElement_IsCentredOnTheCursor_OnTheDots()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.SetTool(EditorTool.AddBlock);

        GridPoint position = editor.TidyPosition(new GridPoint(11, 5));

        // 6 × 4 block centred at x = 11 would start at 8; its signal row (y + 2) lies on the dot at y = 6.
        Assert.Equal(new GridPoint(8, 4), position);
    }

    [Fact]
    public void NewElement_JoinsTheRowOfANearbyPort()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"), "test");
        Element g1 = Named(editor.Diagram, "G1");
        int row = new ElementGeometry(g1).PortPosition(PortRef.In(g1.Id)).Y;
        editor.SetTool(EditorTool.AddSum);

        GridPoint position = editor.TidyPosition(new GridPoint(100, row + 2));

        Assert.Equal(row - 1, position.Y);
    }

    [Fact]
    public void ElementAfterALooseOutput_KeepsTheChainGap()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right)), "test");
        editor.SetTool(EditorTool.AddBlock);

        GridPoint position = editor.TidyPosition(new GridPoint(12, 3));

        Assert.Equal(new GridPoint(6 + PlacementTidy.ChainGap, 0), position);
    }

    [Fact]
    public void Placement_NeverOverlapsAnExistingElement()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(Diagram.Empty.AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, Orientation.Right)), "test");
        editor.SetTool(EditorTool.AddBlock);

        GridPoint position = editor.TidyPosition(new GridPoint(3, 2));

        GridRectangle placed = new(position.X, position.Y, 6, 4);
        Assert.True(placed.X >= 6 + 1 || placed.Right <= -1 || placed.Y >= 4 + 1 || placed.Bottom <= -1);
    }

    [Fact]
    public void ToolThatPlacesNothing_LeavesTheCursorAsItIs()
    {
        EditorState editor = new(TestTexts.Instance);

        Assert.Equal(new GridPoint(7, 9), editor.TidyPosition(new GridPoint(7, 9)));
    }

    [Fact]
    public void SetSelectedBlockSize_ResizesOnlySelectedBlocks_AsOneUndoableEdit()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n"), "test");
        editor.SelectElement(Named(editor.Diagram, "G1").Id);

        Assert.True(editor.SetSelectedBlockSize(BlockSize.Large));
        Assert.Equal(BlockSize.Large, ((BlockElement)Named(editor.Diagram, "G1")).Size);
        Assert.Equal(BlockSize.Normal, ((BlockElement)Named(editor.Diagram, "G2")).Size);
        Assert.False(editor.SetSelectedBlockSize(BlockSize.Large));

        Assert.True(editor.Undo());
        Assert.Equal(BlockSize.Normal, ((BlockElement)Named(editor.Diagram, "G1")).Size);
    }

    [Fact]
    public void SetSelectedBlockSize_WithoutABlockSelected_DoesNothing()
    {
        EditorState editor = new(TestTexts.Instance);
        editor.Load(Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"), "test");
        editor.SelectElement(Named(editor.Diagram, "U").Id);

        Assert.False(editor.SetSelectedBlockSize(BlockSize.Small));
    }
}
