using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>The canvas of the Windows Forms app (WIN-005): coordinates, fitting, drawing every example.</summary>
public class DiagramCanvasTests
{
    private const string Chain = "wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n";

    private static (EditorState Editor, DiagramCanvas Canvas) Create(string? script = null, int width = 800, int height = 600)
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(width, height) };
        if (script is not null)
        {
            editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        }

        canvas.FitToView();
        return (editor, canvas);
    }

    [Fact]
    public void GridToScreenAndBack_ReturnsTheSameGridPoint()
    {
        (_, DiagramCanvas canvas) = Create(Chain);

        foreach (GridPoint point in new GridPoint[] { new(0, 0), new(7, -3), new(25, 12) })
        {
            PointF screen = canvas.GridToScreen(point.X, point.Y);
            Assert.Equal(point, canvas.ScreenToGrid(Point.Round(screen)));
        }
    }

    [Fact]
    public void ScreenToGrid_RoundsToTheNearestGridPoint()
    {
        (_, DiagramCanvas canvas) = Create(Chain);
        float scale = (float)canvas.View.Transform.Scale;
        PointF origin = canvas.GridToScreen(10, 10);

        Assert.Equal(new GridPoint(10, 10), canvas.ScreenToGrid(Point.Round(new PointF(origin.X + (0.4F * scale), origin.Y - (0.4F * scale)))));
        Assert.Equal(new GridPoint(11, 9), canvas.ScreenToGrid(Point.Round(new PointF(origin.X + (0.6F * scale), origin.Y - (0.6F * scale)))));
    }

    [Fact]
    public void ZoomAt_KeepsThePointUnderTheCursor()
    {
        (_, DiagramCanvas canvas) = Create(Chain);
        Point cursor = Point.Round(canvas.GridToScreen(5, 5));
        double before = canvas.View.Zoom;

        canvas.ZoomAt(120, cursor);

        Assert.True(canvas.View.Zoom > before, "Wheel up zooms in, as on the website.");
        PointF after = canvas.GridToScreen(5, 5);
        Assert.Equal(cursor.X, after.X, 1F);
        Assert.Equal(cursor.Y, after.Y, 1F);

        canvas.ZoomAt(-120, cursor);
        Assert.Equal(before, canvas.View.Zoom, 6);
    }

    [Fact]
    public void PanBy_MovesTheView()
    {
        (_, DiagramCanvas canvas) = Create(Chain);
        PointF before = canvas.GridToScreen(0, 0);

        canvas.PanBy(30, -20);

        PointF after = canvas.GridToScreen(0, 0);
        Assert.Equal((before.X + 30, before.Y - 20), (after.X, after.Y));
    }

    [Theory]
    [MemberData(nameof(ExampleNames))]
    public void EveryExample_FitsIntoTheCanvas_AndDraws(string fileName)
    {
        (EditorState editor, DiagramCanvas canvas) = Create();
        editor.Load(ExampleFiles.Load(fileName), "test");
        canvas.FitToView();

        GridRectangle bounds = DiagramBounds.GetBounds(editor.Diagram);
        PointF topLeft = canvas.GridToScreen(bounds.X, bounds.Y);
        PointF bottomRight = canvas.GridToScreen(bounds.Right, bounds.Bottom);
        Assert.True(topLeft.X >= -0.5F && topLeft.Y >= -0.5F, $"{fileName}: top left {topLeft}");
        Assert.True(bottomRight.X <= 800.5F && bottomRight.Y <= 600.5F, $"{fileName}: bottom right {bottomRight}");

        using var bitmap = new Bitmap(800, 600);
        using Graphics g = Graphics.FromImage(bitmap);
        canvas.Render(g);
        Assert.Equal(editor.Diagram.Wires.Length, canvas.Routes.Count);
    }

    public static TheoryData<string> ExampleNames() => [.. ExampleFiles.FileNames];

    [Fact]
    public void SmallDiagram_IsNotBlownUp()
    {
        (_, DiagramCanvas canvas) = Create(Chain, 1600, 1200);

        Assert.Equal(canvas.MaximumFitScale, (float)canvas.View.Transform.Scale, 3);
    }

    [Fact]
    public void Drawing_UsesTheThemeColours_ForBlocksAndWires()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        canvas.ApplyTheme(Theme.Dark);
        BlockElement block = editor.Diagram.Elements.OfType<BlockElement>().Single();
        Wire wire = editor.Diagram.Wires.First();

        using var bitmap = new Bitmap(800, 600);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Theme.Dark.Surface);
            canvas.Render(g);
        }

        GridRectangle bounds = new ElementGeometry(block).Bounds;
        PointF outline = canvas.GridToScreen(bounds.X + (bounds.Width / 2d), bounds.Y);
        Assert.Equal(Theme.Dark.Text.ToArgb(), Nearest(bitmap, outline, Theme.Dark.Text).ToArgb());
        var route = canvas.Routes[wire.Id];
        PointF middle = canvas.GridToScreen((route[0].X + route[1].X) / 2d, (route[0].Y + route[1].Y) / 2d);
        Assert.Equal(Theme.Dark.TextMuted.ToArgb(), Nearest(bitmap, middle, Theme.Dark.TextMuted).ToArgb());
        Assert.Equal(Theme.Dark.Surface, canvas.BackColor);
    }

    [Fact]
    public void SelectedWire_IsDrawnInTheAccentColour()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);
        Wire wire = editor.Diagram.Wires.First();
        editor.SelectWire(wire.Id, canvas.Routes[wire.Id][0]);

        using var bitmap = new Bitmap(800, 600);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Theme.Light.Surface);
            canvas.Render(g);
        }

        var route = canvas.Routes[wire.Id];
        PointF middle = canvas.GridToScreen((route[0].X + route[1].X) / 2d, (route[0].Y + route[1].Y) / 2d);
        Assert.Equal(Theme.Light.Accent.ToArgb(), Nearest(bitmap, middle, Theme.Light.Accent).ToArgb());
    }

    [Fact]
    public void BlockFormula_IsTheValue_OrTheName_AsOnTheWebsite()
    {
        (_, DiagramCanvas canvas) = Create();

        Assert.Equal(new MathNode.Symbol("G", "1"), canvas.BlockFormula(new BlockElement("e1", "G1", default, null, BlokLab.Engine.Diagrams.Orientation.Right)));
        Assert.IsType<MathNode.Fraction>(canvas.BlockFormula(new BlockElement("e1", "G1", default, "10/(s+1)", BlokLab.Engine.Diagrams.Orientation.Right)));
        Assert.Equal(new MathNode.Symbol("G", "1"), canvas.BlockFormula(new BlockElement("e1", "G1", default, "1/(s+", BlokLab.Engine.Diagrams.Orientation.Right)));
    }

    [Fact]
    public void Routes_AreComputedOncePerDiagram()
    {
        (EditorState editor, DiagramCanvas canvas) = Create(Chain);

        var first = canvas.Routes;
        Assert.Same(first, canvas.Routes);

        editor.Apply(d => d.WithTitle("x"), "tytuł");
        Assert.NotSame(first, canvas.Routes);
    }

    [Fact]
    public void EmptyCanvas_IsCentredAtTheDefaultScale()
    {
        (_, DiagramCanvas canvas) = Create();

        Assert.Equal(canvas.MaximumFitScale, (float)canvas.View.Transform.Scale, 3);
        Assert.Equal(new PointF(400, 300), canvas.GridToScreen(0, 0));
    }

    // The pixel closest to the expected colour within two pixels of a point (lines are anti-aliased).
    private static Color Nearest(Bitmap bitmap, PointF at, Color expected)
    {
        Color best = Color.Empty;
        int bestDistance = int.MaxValue;
        for (int dx = -2; dx <= 2; dx++)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                Color c = bitmap.GetPixel((int)MathF.Round(at.X) + dx, (int)MathF.Round(at.Y) + dy);
                int distance = Math.Abs(c.R - expected.R) + Math.Abs(c.G - expected.G) + Math.Abs(c.B - expected.B);
                if (distance < bestDistance)
                {
                    (best, bestDistance) = (c, distance);
                }
            }
        }

        return best;
    }
}
