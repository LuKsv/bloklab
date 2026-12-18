using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>A long equation: the field shows on which side a part is hidden, and the wheel with Shift moves it sideways.</summary>
public class EquationEditorOverflowTests
{
    private const string Long = "x''' + 2x'' + 4x' + 13x + 7x + 8x + 9x + 10x + 11x + 12x = sin(3t) + cos(2t) + e^(-t)";

    private static EquationEditor Editor(string text, int width = 300)
    {
        var editor = new EquationEditor { Size = new Size(width, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        return editor;
    }

    [Fact]
    public void AShortEquation_HasNoArrows()
    {
        using EquationEditor editor = Editor("x' + x = 1");
        editor.Document.MoveEnd();

        Assert.False(editor.IsCutOnTheLeft);
        Assert.False(editor.IsCutOnTheRight);
        Assert.Equal(Rectangle.Empty, editor.LeftArrowBounds);
        Assert.Equal(Rectangle.Empty, editor.RightArrowBounds);
    }

    [Fact]
    public void ALongEquation_ShowsTheArrowOnTheHiddenSide()
    {
        using EquationEditor editor = Editor(Long);
        editor.Document.MoveHome();
        editor.WheelSideways(120 * 100);

        Assert.False(editor.IsCutOnTheLeft);
        Assert.True(editor.IsCutOnTheRight);
        Assert.NotEqual(Rectangle.Empty, editor.RightArrowBounds);

        editor.WheelSideways(-120 * 100);

        Assert.True(editor.IsCutOnTheLeft);
        Assert.False(editor.IsCutOnTheRight);
        Assert.Equal(Rectangle.Empty, editor.RightArrowBounds);
    }

    [Fact]
    public void TheWheel_MovesTheFormulaSideways_WithinItsWidth()
    {
        using EquationEditor editor = Editor(Long);
        editor.WheelSideways(120 * 100);
        Assert.Equal(0F, editor.ScrollOffset);

        editor.WheelSideways(-120);
        float one = editor.ScrollOffset;
        Assert.True(one > 0, "One notch did not move the formula.");

        editor.WheelSideways(-120 * 100);
        float end = editor.ScrollOffset;
        editor.WheelSideways(-120);
        Assert.Equal(end, editor.ScrollOffset);
        Assert.True(end > one);
    }

    [Fact]
    public void TheRightArrow_FadesTheEdge_AndShowsTheAccent()
    {
        using EquationEditor editor = Editor(Long);
        editor.WheelSideways(120 * 100);
        Rectangle arrow = editor.RightArrowBounds;

        using var bitmap = new Bitmap(editor.Width, editor.Height);
        editor.DrawToBitmap(bitmap, new Rectangle(Point.Empty, editor.Size));
        bool accent = false;
        for (int x = arrow.Left; x < arrow.Right && !accent; x++)
        {
            for (int y = arrow.Top; y < arrow.Bottom && !accent; y++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                accent = pixel.B > pixel.R + 40;
            }
        }

        Assert.True(accent, "No arrow in the accent colour at the right edge.");
    }
}
