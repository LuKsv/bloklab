using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>Placing elements from the palette (WIN-006): through the shared editor core, snapped to the grid, named automatically.</summary>
public class PlacementTests
{
    private static (EditorState Editor, DiagramCanvas Canvas) Create()
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        canvas.FitToView();
        return (editor, canvas);
    }

    [Fact]
    public void Click_WithAPlacementTool_PlacesTheElementCentredOnTheCursor_OnTheGridDots()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);
        Point click = Point.Round(canvas.GridToScreen(5.3, -2.4));

        Element placed = Assert.IsType<BlockElement>(canvas.PlaceAt(click));

        // The block (6 × 4) is centred on the click at x = 5 and its signal row lies on a dot at y = -2.
        Assert.Equal(new GridPoint(2, -4), placed.Position);
        Assert.Equal("G1", placed.Name);
        Assert.Single(editor.Diagram.Elements);
    }

    [Fact]
    public void AfterAPlacement_TheNewElementIsSelected_AndTheToolGoesBackToSelecting()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);

        Element placed = canvas.PlaceAt(Point.Round(canvas.GridToScreen(0, 0)))!;

        Assert.Equal(EditorTool.Select, editor.Tool);
        Assert.Equal([placed.Id], editor.Selection);
        Assert.Null(canvas.PlaceAt(Point.Round(canvas.GridToScreen(20, 0))));
    }

    [Fact]
    public void NextElement_SnapsIntoTheRowOfTheLooseOutput_AtARegularDistance()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        Element g1 = canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(0, 0)))!;

        // Dropped about 10 units to the right and one row too high: it still lands in the row of G1's output, 6 units after it.
        Element g2 = canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(13, -1)))!;

        GridRectangle first = new ElementGeometry(g1).Bounds;
        Assert.Equal(first.Right + PlacementTidy.ChainGap, g2.Position.X);
        Assert.Equal(g1.Position.Y, g2.Position.Y);
    }

    [Fact]
    public void ElementDroppedOnAnotherOne_IsPushedAside_NeverOnTopOfIt()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        Element first = canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(0, 0)))!;

        Element second = canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(0, 0)))!;

        GridRectangle a = new ElementGeometry(first).Bounds;
        GridRectangle b = new ElementGeometry(second).Bounds;
        Assert.True(b.X >= a.Right || a.X >= b.Right || b.Y >= a.Bottom || a.Y >= b.Bottom);
    }

    [Fact]
    public void Names_AreAutomatic_AndEachPlacementCanBeUndone()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);

        canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(0, 0)));
        canvas.DropTool(EditorTool.AddBlock, Point.Round(canvas.GridToScreen(10, 0)));
        canvas.DropTool(EditorTool.AddSum, Point.Round(canvas.GridToScreen(-6, 0)));

        Assert.Equal(["G1", "G2", "S1"], editor.Diagram.Elements.Select(e => e.Name));
        Assert.True(editor.Undo());
        Assert.Equal(["G1", "G2"], editor.Diagram.Elements.Select(e => e.Name));
    }

    [Fact]
    public void FivePlacements_BuildAChain_UYGSH()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        (EditorTool Tool, int X)[] steps = [(EditorTool.AddInput, -20), (EditorTool.AddSum, -14), (EditorTool.AddBlock, -8), (EditorTool.AddBranch, 2), (EditorTool.AddOutput, 8)];

        foreach ((EditorTool tool, int x) in steps)
        {
            canvas.DropTool(tool, Point.Round(canvas.GridToScreen(x, 0)));
        }

        Assert.Equal(["U", "S1", "G1", "P1", "Y"], editor.Diagram.Elements.Select(e => e.Name));
        // Tidy at once: every element in one row, in the order they were dropped, none on top of another.
        int[] rows = [.. editor.Diagram.Elements.Where(e => e is not BranchElement).Select(e =>
        {
            var geometry = new ElementGeometry(e);
            return geometry.PortPosition(geometry.Ports.First(p => p.Side is Side.Left or Side.Right).Reference).Y;
        })];
        Assert.Single(rows.Distinct());
        int[] lefts = [.. editor.Diagram.Elements.Where(e => e is not BranchElement).Select(e => e.Position.X)];
        Assert.Equal(lefts.Order(), lefts);
    }

    [Fact]
    public void Ghost_FollowsTheCursor_OnlyForPlacementTools()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();

        canvas.PreviewAt(Point.Round(canvas.GridToScreen(3, 4)));
        Assert.Null(canvas.Preview);

        editor.SetTool(EditorTool.AddSum);
        canvas.PreviewAt(Point.Round(canvas.GridToScreen(3, 4)));
        SumElement ghost = Assert.IsType<SumElement>(canvas.Preview);
        // The junction (2 × 2) is centred on the cursor and its signal row lies on a dot.
        Assert.Equal(new GridPoint(2, 3), ghost.Position);
        Assert.Equal("S1", ghost.Name);
        Assert.Empty(editor.Diagram.Elements);

        canvas.PreviewAt(null);
        Assert.Null(canvas.Preview);
    }

    [Fact]
    public void Ghost_IsDrawnHalfTransparent()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);
        canvas.PreviewAt(Point.Round(canvas.GridToScreen(0, 0)));

        using var bitmap = new Bitmap(800, 600);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            canvas.Render(g);
        }

        // The top edge of the ghost block: grey, not the full text colour.
        PointF edge = canvas.GridToScreen(-1, -2);
        Color c = bitmap.GetPixel((int)MathF.Round(edge.X), (int)MathF.Round(edge.Y));
        Assert.True(c.R < 250 && c.R > WinForms.Theming.Theme.Light.Text.R + 40, $"edge is {c}");
    }

    [Fact]
    public void SelectTool_PlacesNothing()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();

        Assert.Null(canvas.PlaceAt(new Point(100, 100)));
        Assert.Empty(editor.Diagram.Elements);
    }

    [Fact]
    public void PaletteTool_DragData_IsAcceptedByTheCanvas()
    {
        using var form = new MainForm(() => false);
        PaletteTool output = form.PaletteTools.Single(t => t.Tool == EditorTool.AddOutput);

        DataObject data = output.DragData();

        Assert.True(data.TryGetData(DiagramCanvas.ToolDataFormat, out string? tool));
        Assert.Equal(nameof(EditorTool.AddOutput), tool);
        Assert.Equal(DropSupport.Available, form.Canvas.AllowDrop);
    }

    [Fact]
    public void FirstPlacement_DoesNotMoveTheView()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        var before = canvas.View.Transform;
        editor.SetTool(EditorTool.AddBlock);

        canvas.PlaceAt(new Point(100, 100));

        Assert.Equal(before, canvas.View.Transform);
    }
}
