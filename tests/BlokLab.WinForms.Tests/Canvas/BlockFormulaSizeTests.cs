using System.Drawing;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Export;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Tests.Snapshots;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>
/// The transfer function in a block with a value is as readable as the name above it (NAP-053): at zoom 100% its smallest
/// digits are at least 70% of the name, and the direction arrow stands beside the formula, not over it.
/// </summary>
public class BlockFormulaSizeTests
{
    public static TheoryData<string> Numeric() =>
        [.. ExampleFiles.FileNames.Where(file => ExampleFiles.Load(file).Elements.OfType<BlockElement>().Any(block => block.Value is not null))];

    [Theory]
    [MemberData(nameof(Numeric))]
    public void TheFormulaInABlock_IsAtLeast70PercentOfItsName(string file)
    {
        using var canvas = new DiagramCanvas(new EditorState(Ui.EditorTexts));
        const float Scale = DiagramCanvas.DefaultScale;
        float name = DiagramCanvas.LabelSize * Scale;
        foreach (BlockElement block in ExampleFiles.Load(file).Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            GridRectangle bounds = new ElementGeometry(block).Bounds;
            RectangleF rect = new(0, 0, bounds.Width * Scale, bounds.Height * Scale);
            (MathBox box, RectangleF area) = canvas.BlockFormulaLayout(block, rect, Scale)!.Value;

            float smallest = box.Items.OfType<MathPrimitive.TextRun>().Min(run => run.Size);
            Assert.True(smallest >= 0.7F * name, $"{file} {block.Name} = {block.Value}: {smallest:0.0} px < 70% of {name:0.0} px");
            Assert.True(box.Width <= area.Width + 0.5F && box.Height <= area.Height + 0.5F, $"{file} {block.Name}: the formula does not fit");
        }
    }

    [Fact]
    public void TheDirectionArrow_DoesNotTakeTheRoomOfTheFormula()
    {
        using var canvas = new DiagramCanvas(new EditorState(Ui.EditorTexts));
        BlockElement block = new("b", "G1", new GridPoint(0, 0), "1/(s+1)", BlokLab.Engine.Diagrams.Orientation.Right, BlockSize.Normal);
        RectangleF rect = new(0, 0, 120, 80);

        RectangleF area = canvas.BlockFormulaLayout(block, rect, DiagramCanvas.DefaultScale)!.Value.Area;

        Assert.True(area.Right <= rect.Right - (DiagramCanvas.DirectionRoom * DiagramCanvas.DefaultScale) + 0.01F);
    }

    [Fact]
    public void TheNumericExample25_LooksAsApproved()
    {
        using Bitmap picture = DiagramImage.Render(ExampleFiles.Load(ExampleFiles.FileNames.Single(file => file.StartsWith("25", StringComparison.Ordinal))), Theme.Light, 1200);

        SnapshotAssert.Matches("blocks-numeric-25", picture);
    }
}
