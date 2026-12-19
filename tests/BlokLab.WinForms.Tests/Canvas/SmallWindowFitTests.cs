using System.Drawing;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Examples;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>
/// In a small window the editor does not shrink a large diagram until it is unreadable (NAP-055): it stays at 60% of the
/// default scale and the view is moved to reach the rest; a picture (read only) still shows the whole diagram.
/// </summary>
public class SmallWindowFitTests
{
    private static DiagramCanvas Canvas(bool readOnly)
    {
        var editor = new EditorState(Ui.EditorTexts);
        editor.Load(ExampleFiles.Load(ExampleFiles.FileNames.Single(file => file.StartsWith("07", StringComparison.Ordinal))), "07");
        var canvas = new DiagramCanvas(editor) { Size = new Size(560, 380) };
        canvas.ReadOnly = readOnly;
        canvas.FitToView();
        return canvas;
    }

    [Fact]
    public void ALargeDiagram_IsFittedNoSmallerThanTheMinimum_AndCanBeMoved()
    {
        using DiagramCanvas canvas = Canvas(readOnly: false);

        Assert.True(canvas.View.Transform.Scale >= canvas.MinimumFitScale - 0.001, $"{canvas.View.Transform.Scale}");
        PointF before = canvas.GridToScreen(0, 0);
        canvas.PanBy(-200, 0);
        Assert.Equal(before.X - 200, canvas.GridToScreen(0, 0).X, 3);
    }

    [Fact]
    public void APicture_StillShowsTheWholeDiagram()
    {
        using DiagramCanvas canvas = Canvas(readOnly: true);
        GridRectangle bounds = DiagramBounds.GetBounds(canvas.Editor.Diagram);

        PointF right = canvas.GridToScreen(bounds.Right, bounds.Bottom);
        Assert.True(right.X <= canvas.ClientSize.Width && right.Y <= canvas.ClientSize.Height);
        Assert.True(canvas.View.Transform.Scale < canvas.MinimumFitScale);
    }
}
