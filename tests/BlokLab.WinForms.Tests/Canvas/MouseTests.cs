using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Canvas;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>The mouse on the canvas (WIN-007): hit-testing, selecting, moving, connecting, branching, deleting.</summary>
public class MouseTests
{
    private static (EditorState Editor, DiagramCanvas Canvas) Create(string script)
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        canvas.FitToView();
        return (editor, canvas);
    }

    private static Element Named(EditorState editor, string name) => editor.Diagram.Elements.Single(e => e.Name == name);

    private static Point Center(DiagramCanvas canvas, Element element)
    {
        GridRectangle b = new ElementGeometry(element).Bounds;
        return Point.Round(canvas.GridToScreen(b.X + (b.Width / 2d), b.Y + (b.Height / 2d)));
    }

    private static Point PortPoint(DiagramCanvas canvas, Element element, PortRef port)
    {
        GridPoint at = new ElementGeometry(element).PortPosition(port);
        return Point.Round(canvas.GridToScreen(at.X, at.Y));
    }

    private const string Chain = "wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n";

    [Fact]
    public void HitTest_FindsPortsBeforeElements_ElementsBeforeWires_AndEmptySpace()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        Wire wire = editor.Diagram.Wires.First();
        var route = canvas.Routes[wire.Id];

        Assert.Equal(new CanvasHit.Port(PortRef.In(g1.Id)), canvas.HitTest(PortPoint(canvas, g1, PortRef.In(g1.Id))));
        Assert.Equal(new CanvasHit.Element(g1.Id), canvas.HitTest(Center(canvas, g1)));
        Point onWire = Point.Round(canvas.GridToScreen((route[0].X + route[^1].X) / 2d, route[0].Y));
        var hit = Assert.IsType<CanvasHit.Wire>(canvas.HitTest(onWire));
        Assert.Equal(wire.Id, hit.WireId);
        Assert.Equal(route[0].Y, hit.PointOnWire.Y);
        Assert.IsType<CanvasHit.None>(canvas.HitTest(new Point(2, 2)));
    }

    [Fact]
    public void Click_SelectsAnElement_ShiftClickAdds_ClickOnEmptyClears()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        Element y = Named(editor, "Y");

        canvas.PointerDown(Center(canvas, g1), shift: false);
        canvas.PointerUp(Center(canvas, g1));
        Assert.Equal([g1.Id], editor.Selection);

        canvas.PointerDown(Center(canvas, y), shift: true);
        canvas.PointerUp(Center(canvas, y));
        Assert.Equal(2, editor.Selection.Count);

        canvas.PointerDown(new Point(2, 2), shift: false);
        canvas.PointerUp(new Point(2, 2));
        Assert.Empty(editor.Selection);
    }

    [Fact]
    public void Frame_SelectsTheElementsInside()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        GridRectangle b = new ElementGeometry(g1).Bounds;
        Point from = Point.Round(canvas.GridToScreen(b.X - 1, b.Y - 1));
        Point to = Point.Round(canvas.GridToScreen(b.Right + 1, b.Bottom + 1));

        canvas.PointerDown(new Point(from.X, from.Y), shift: false);
        canvas.PointerMove(to);
        Assert.NotNull(canvas.Frame);
        canvas.PointerUp(to);

        Assert.Equal([g1.Id], editor.Selection);
        Assert.Null(canvas.Frame);
    }

    [Fact]
    public void Drag_MovesTheSelectionOnTheGrid_AsOneUndoStep()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        GridPoint before = g1.Position;
        Point start = Center(canvas, g1);
        float scale = (float)canvas.View.Transform.Scale;

        canvas.PointerDown(start, shift: false);
        canvas.PointerMove(new Point(start.X + (int)(2 * scale), start.Y));
        canvas.PointerMove(new Point(start.X + (int)(3 * scale), start.Y + (int)(2 * scale)));
        canvas.PointerUp(new Point(start.X + (int)(3 * scale), start.Y + (int)(2 * scale)));

        Assert.Equal(new GridPoint(before.X + 3, before.Y + 2), Named(editor, "G1").Position);
        Assert.True(editor.Undo());
        Assert.Equal(before, Named(editor, "G1").Position);
    }

    [Fact]
    public void DragFromPortToPort_ConnectsThem()
    {
        (EditorState editor, DiagramCanvas canvas) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        Element g1 = Named(editor, "G1");
        Element y = Named(editor, "Y");
        Wire toY = editor.Diagram.Wires.Single(w => w.To.ElementId == y.Id);
        editor.Apply(d => d.Disconnect(toY.Id), "usuń");
        Assert.Null(editor.Diagram.IncomingWire(PortRef.In(y.Id)));

        canvas.PointerDown(PortPoint(canvas, g1, PortRef.Out(g1.Id)), shift: false);
        Assert.True(canvas.IsConnecting);
        canvas.PointerMove(PortPoint(canvas, y, PortRef.In(y.Id)));
        canvas.PointerUp(PortPoint(canvas, y, PortRef.In(y.Id)));

        Wire made = Assert.IsType<Wire>(editor.Diagram.IncomingWire(PortRef.In(y.Id)));
        Assert.Equal(PortRef.Out(g1.Id), made.From);
        Assert.False(canvas.IsConnecting);
    }

    [Fact]
    public void ConnectionDroppedOnEmptySpace_IsCancelled()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        int wires = editor.Diagram.Wires.Length;

        canvas.PointerDown(PortPoint(canvas, g1, PortRef.Out(g1.Id)), shift: false);
        canvas.PointerUp(new Point(2, 2));

        Assert.Equal(wires, editor.Diagram.Wires.Length);
        Assert.Null(editor.ConnectionStart);
    }

    [Fact]
    public void DragFromAWire_ToAFreeInput_AddsABranch()
    {
        (EditorState editor, DiagramCanvas canvas) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        editor.SetTool(EditorTool.AddBlock);
        Element h1 = canvas.PlaceAt(Point.Round(canvas.GridToScreen(0, 12)))!;
        editor.SetTool(EditorTool.Select);
        Element g1 = Named(editor, "G1");
        Wire wire = editor.Diagram.Wires.Single(w => w.From.ElementId == g1.Id);
        var route = canvas.Routes[wire.Id];
        Point onWire = Point.Round(canvas.GridToScreen((route[0].X + route[^1].X) / 2d, route[0].Y));

        canvas.PointerDown(onWire, shift: false);
        Assert.Equal(wire.Id, editor.SelectedWireId);
        canvas.PointerUp(PortPoint(canvas, h1, PortRef.In(h1.Id)));

        Assert.Contains(editor.Diagram.Elements, e => e is BranchElement);
        Assert.NotNull(editor.Diagram.IncomingWire(PortRef.In(h1.Id)));
    }

    [Fact]
    public void DeleteKey_RemovesTheSelection()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        canvas.PointerDown(Center(canvas, g1), shift: false);
        canvas.PointerUp(Center(canvas, g1));

        canvas.PressKey(Keys.Delete);

        Assert.DoesNotContain(editor.Diagram.Elements, e => e.Id == g1.Id);
        Assert.True(editor.Undo());
    }

    [Fact]
    public void Cursors_DependOnToolAndWhatIsUnderTheMouse()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");

        Assert.Same(Cursors.SizeAll, canvas.CursorFor(new CanvasHit.Element(g1.Id)));
        Assert.Same(Cursors.Cross, canvas.CursorFor(new CanvasHit.Port(PortRef.In(g1.Id))));
        Assert.Same(Cursors.Default, canvas.CursorFor(new CanvasHit.None()));
        editor.SetTool(EditorTool.AddSum);
        Assert.Same(Cursors.Cross, canvas.CursorFor(new CanvasHit.None()));
        editor.SetTool(EditorTool.Pan);
        Assert.Same(Cursors.Hand, canvas.CursorFor(new CanvasHit.None()));
    }

    private static Point TipOf(EditorState editor, DiagramCanvas canvas, PortRef port)
    {
        PortStub stub = PortStub.OfDiagram(editor.Diagram).Single(candidate => candidate.Port == port);
        return Point.Round(canvas.GridToScreen(stub.End.X, stub.End.Y));
    }

    private static (EditorState Editor, DiagramCanvas Canvas, Element G1, Element Y) ChainWithOpenEnd()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");
        Element y = Named(editor, "Y");
        editor.Apply(d => d.Disconnect(d.Wires.Single(w => w.To.ElementId == y.Id).Id), "usuń");
        return (editor, canvas, g1, y);
    }

    [Fact]
    public void TipOfALooseEnd_IsGrabbedLikeThePort_AndSoIsAnyPointAlongIt()
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        editor.Load(Diagram.Empty
            .AddElement(new BlockElement(string.Empty, "G1", new GridPoint(0, 0), null, BlokLab.Engine.Diagrams.Orientation.Right))
            .AddElement(new OutputElement(string.Empty, "Y", new GridPoint(30, 1))), "test");
        canvas.FitToView();
        Element g1 = Named(editor, "G1");
        Element y = Named(editor, "Y");

        Assert.Equal(new CanvasHit.Port(PortRef.Out(g1.Id)), canvas.HitTest(TipOf(editor, canvas, PortRef.Out(g1.Id))));
        PortStub stub = PortStub.OfDiagram(editor.Diagram).Single(candidate => candidate.Port == PortRef.In(y.Id));
        Point middle = Point.Round(canvas.GridToScreen((stub.Start.X + stub.End.X) / 2d, stub.Start.Y));
        Assert.Equal(new CanvasHit.Port(PortRef.In(y.Id)), canvas.HitTest(middle));
    }

    [Fact]
    public void PullingOneLooseEndToTheOther_ConnectsThem()
    {
        (EditorState editor, DiagramCanvas canvas, Element g1, Element y) = ChainWithOpenEnd();

        canvas.PointerDown(TipOf(editor, canvas, PortRef.Out(g1.Id)), shift: false);
        Assert.True(canvas.IsConnecting);
        canvas.PointerMove(new Point(300, 300));
        canvas.PointerMove(TipOf(editor, canvas, PortRef.In(y.Id)));
        canvas.PointerUp(TipOf(editor, canvas, PortRef.In(y.Id)));

        Assert.Equal(PortRef.Out(g1.Id), editor.Diagram.IncomingWire(PortRef.In(y.Id))?.From);
        Assert.False(canvas.IsConnecting);
    }

    [Fact]
    public void WireDroppedOnTheBodyOfAnElement_GoesToItsFreePort()
    {
        (EditorState editor, DiagramCanvas canvas, Element g1, Element y) = ChainWithOpenEnd();

        canvas.PointerDown(TipOf(editor, canvas, PortRef.Out(g1.Id)), shift: false);
        canvas.PointerUp(Center(canvas, y));

        Assert.NotNull(editor.Diagram.IncomingWire(PortRef.In(y.Id)));
    }

    [Fact]
    public void LooseInput_DroppedOnAWire_CreatesANodeThere()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        editor.SetTool(EditorTool.AddBlock);
        Element h1 = canvas.PlaceAt(Point.Round(canvas.GridToScreen(0, 12)))!;
        Wire wire = editor.Diagram.Wires.Single(w => w.From.ElementId == Named(editor, "G1").Id);
        var route = canvas.Routes[wire.Id];
        Point onWire = Point.Round(canvas.GridToScreen((route[0].X + route[^1].X) / 2d, route[0].Y));

        canvas.PointerDown(TipOf(editor, canvas, PortRef.In(h1.Id)), shift: false);
        canvas.PointerMove(onWire);
        canvas.PointerUp(onWire);

        Assert.Single(editor.Diagram.Elements.OfType<BranchElement>());
        Assert.NotNull(editor.Diagram.IncomingWire(PortRef.In(h1.Id)));
        Assert.Null(editor.ConnectionStart);
    }

    [Fact]
    public void LooseOutput_DroppedOnAWire_ChangesNothing()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        editor.SetTool(EditorTool.AddBlock);
        Element h1 = canvas.PlaceAt(Point.Round(canvas.GridToScreen(0, 12)))!;
        Wire wire = editor.Diagram.Wires.Single(w => w.From.ElementId == Named(editor, "G1").Id);
        var route = canvas.Routes[wire.Id];
        Point onWire = Point.Round(canvas.GridToScreen((route[0].X + route[^1].X) / 2d, route[0].Y));
        int wires = editor.Diagram.Wires.Length;

        canvas.PointerDown(TipOf(editor, canvas, PortRef.Out(h1.Id)), shift: false);
        canvas.PointerUp(onWire);

        Assert.Equal(wires, editor.Diagram.Wires.Length);
        Assert.Empty(editor.Diagram.Elements.OfType<BranchElement>());
    }

    [Fact]
    public void PullingAWire_DrawsWithoutErrors_AtEveryStep()
    {
        (EditorState editor, DiagramCanvas canvas, Element g1, Element y) = ChainWithOpenEnd();
        using var bitmap = new Bitmap(800, 600);
        using Graphics g = Graphics.FromImage(bitmap);

        canvas.PointerDown(TipOf(editor, canvas, PortRef.Out(g1.Id)), shift: false);
        foreach (Point at in new[] { new Point(400, 100), TipOf(editor, canvas, PortRef.In(y.Id)), Center(canvas, y), new Point(1, 1) })
        {
            canvas.PointerMove(at);
            canvas.Render(g);
        }

        canvas.PointerUp(new Point(1, 1));
        canvas.Render(g);
        Assert.Null(editor.ConnectionStart);
    }

    [Fact]
    public void RightClickMenuOnABlock_OffersFlipAndSizes_AndResizes()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Element g1 = Named(editor, "G1");

        using ContextMenuStrip menu = canvas.BuildContextMenu(Center(canvas, g1))!;

        Assert.Equal(["flip", "size-Small", "size-Normal", "size-Large"], menu.Items.Cast<ToolStripItem>().Select(item => item.Name));
        Assert.True(((ToolStripMenuItem)menu.Items["size-Normal"]!).Checked);
        Assert.Equal([g1.Id], editor.Selection);
        menu.Items["size-Large"]!.PerformClick();
        Assert.Equal(BlockSize.Large, ((BlockElement)Named(editor, "G1")).Size);
    }

    [Fact]
    public void RightClickOnEmptySpaceOrANonBlock_HasNoMenu()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);

        Assert.Null(canvas.BuildContextMenu(new Point(2, 2)));
        Assert.Null(canvas.BuildContextMenu(Center(canvas, Named(editor, "Y"))));
    }

    [Fact]
    public void DraggingNearAnotherElementsRow_PullsIntoLine_ShowsAGuide_AndTheGuideGoesWhenTheButtonIsReleased()
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G1", new GridPoint(0, 0), null, BlokLab.Engine.Diagrams.Orientation.Right))
            .AddElement(new BlockElement("e2", "G2", new GridPoint(20, 3), null, BlokLab.Engine.Diagrams.Orientation.Right));
        editor.Load(diagram, "test");
        canvas.FitToView();
        Element g2 = Named(editor, "G2");
        Point start = Center(canvas, g2);
        double scale = canvas.View.Transform.Scale;

        canvas.PointerDown(start, shift: false);
        canvas.PointerMove(new Point(start.X, start.Y - (int)Math.Round(2 * scale)));

        Assert.Equal(new GridPoint(20, 0), Named(editor, "G2").Position);
        Assert.Contains(canvas.AlignmentLines, line => !line.Vertical && line.Position == 2d);
        canvas.PointerUp(new Point(start.X, start.Y - (int)Math.Round(2 * scale)));
        Assert.Empty(canvas.AlignmentLines);
    }
}
