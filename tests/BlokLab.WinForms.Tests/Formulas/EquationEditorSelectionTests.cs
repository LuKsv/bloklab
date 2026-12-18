using BlokLab.Editing.Equations;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The selection in the equation field: drawn in the accent colour, replaced by typing, made by the mouse.</summary>
public class EquationEditorSelectionTests
{
    private static EquationEditor Editor(string text)
    {
        var editor = new EquationEditor { Size = new Size(480, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        return editor;
    }

    private static float CaretX(EquationEditor editor, EquationRow row, int index)
    {
        EquationCaret kept = editor.Document.Caret;
        EquationSelection? selection = editor.Document.Selection;
        editor.Document.MoveTo(new EquationCaret(row, index));
        float x = editor.CaretBounds.X;
        if (selection is { } restored)
        {
            editor.Document.Select(restored);
        }
        else
        {
            editor.Document.MoveTo(kept);
        }

        return x;
    }

    [Fact]
    public void TheSelection_IsHighlightedFromItsStartToItsEnd_InTheAccentColour()
    {
        using EquationEditor editor = Editor("x' + 4x = 1");
        editor.Document.Select(new EquationSelection(editor.Document.Root, 5, 7));

        RectangleF bounds = editor.SelectionBounds;

        Assert.Equal(CaretX(editor, editor.Document.Root, 5), bounds.Left, 0.5F);
        Assert.Equal(CaretX(editor, editor.Document.Root, 7), bounds.Right, 0.5F);
        using var bitmap = new Bitmap(editor.Width, editor.Height);
        editor.DrawToBitmap(bitmap, new Rectangle(Point.Empty, editor.Size));
        Color middle = bitmap.GetPixel((int)((bounds.Left + bounds.Right) / 2), (int)bounds.Top + 2);
        Assert.True(middle.B > middle.R + 20, $"The highlight is not tinted by the accent: {middle}.");
    }

    [Fact]
    public void WithoutASelection_NothingIsHighlighted()
    {
        using EquationEditor editor = Editor("x' + 4x = 1");

        Assert.Equal(RectangleF.Empty, editor.SelectionBounds);
    }

    [Fact]
    public void ASelectedFraction_IsHighlightedOverItsWholeHeight()
    {
        using EquationEditor editor = Editor("x' + x = 1/2");
        float rowHeight;
        editor.Document.Select(new EquationSelection(editor.Document.Root, 0, 2));
        rowHeight = editor.SelectionBounds.Height;

        editor.Document.Select(new EquationSelection(editor.Document.Root, 0, editor.Document.Root.Items.Count));

        Assert.True(editor.SelectionBounds.Height > rowHeight * 1.5F, $"{editor.SelectionBounds.Height} vs {rowHeight}");
    }

    [Fact]
    public void Typing_ReplacesTheSelection_AndADragSelects()
    {
        using EquationEditor editor = Editor("x' + 4x = 1");
        EquationRow root = editor.Document.Root;
        var start = new Point((int)CaretX(editor, root, 5) + 1, editor.Height / 2);
        var end = new Point((int)CaretX(editor, root, 7) + 1, editor.Height / 2);

        editor.SelectBetween(start, end);
        Assert.Equal(new EquationSelection(root, 5, 7), editor.Document.Selection);
        editor.Document.Type('2');

        Assert.Equal("x' + 2 = 1", editor.Text);
        Assert.Equal(RectangleF.Empty, editor.SelectionBounds);
    }

    [Fact]
    public void ADoubleClick_SelectsTheNumber()
    {
        using EquationEditor editor = Editor("x' + 125 = 1");
        EquationRow root = editor.Document.Root;

        editor.SelectWordAt(new Point((int)CaretX(editor, root, 6) + 1, editor.Height / 2));

        Assert.Equal(new EquationSelection(root, 5, 8), editor.Document.Selection);
    }
}
