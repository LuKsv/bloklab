using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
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
    public void Click_WithAPlacementTool_PlacesTheElementOnTheGridPointUnderTheCursor()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);
        Point click = Point.Round(canvas.GridToScreen(5.3, -2.4));

        Element placed = Assert.IsType<BlockElement>(canvas.PlaceAt(click));

        Assert.Equal(new GridPoint(5, -2), placed.Position);
        Assert.Equal("G1", placed.Name);
        Assert.Single(editor.Diagram.Elements);
    }

    [Fact]
    public void Names_AreAutomatic_AndEachPlacementCanBeUndone()
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.SetTool(EditorTool.AddBlock);

        canvas.PlaceAt(Point.Round(canvas.GridToScreen(0, 0)));
        canvas.PlaceAt(Point.Round(canvas.GridToScreen(10, 0)));
        editor.SetTool(EditorTool.AddSum);
        canvas.PlaceAt(Point.Round(canvas.GridToScreen(-6, 0)));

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
        Assert.Equal([-20, -14, -8, 2, 8], editor.Diagram.Elements.Select(e => e.Position.X));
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
        Assert.Equal(new GridPoint(3, 4), ghost.Position);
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
        PointF edge = canvas.GridToScreen(3, 0);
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
        Assert.True(form.Canvas.AllowDrop);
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
