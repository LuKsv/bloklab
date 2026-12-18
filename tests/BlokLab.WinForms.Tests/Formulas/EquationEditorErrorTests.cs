using BlokLab.Editing.Equations;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The place of a parse error in the equation field: a red wave under the element, and the caret goes there on request.</summary>
public class EquationEditorErrorTests
{
    private static EquationEditor Editor(string text)
    {
        var editor = new EquationEditor { Size = new Size(480, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        return editor;
    }

    // The bounds of the glyphs of the element: where the caret stands before it and after it.
    private static (float Left, float Right) ElementSpan(EquationEditor editor, EquationRow row, int index)
    {
        editor.Document.MoveTo(new EquationCaret(row, index));
        float left = editor.CaretBounds.X;
        editor.Document.MoveTo(new EquationCaret(row, index + 1));
        return (left, editor.CaretBounds.X);
    }

    [Fact]
    public void TheWave_StandsUnderTheElementInTheDenominator()
    {
        using EquationEditor editor = Editor("x' + x = (1)/(2a)");
        EquationFraction fraction = Assert.IsType<EquationFraction>(editor.Document.Root.Items[^1]);
        int position = editor.Text.IndexOf('a', StringComparison.Ordinal);

        editor.ShowErrorAt(position);

        Assert.Equal(new EquationCaret(fraction.Denominator, 1), editor.ErrorPlace);
        (float left, float right) = ElementSpan(editor, fraction.Denominator, 1);
        Assert.Equal(left, editor.ErrorBounds.Left, 0.5F);
        Assert.Equal(right, editor.ErrorBounds.Right, 0.5F);
    }

    [Fact]
    public void TheWave_StandsUnderTheElementInTheExponent_AndIsRed()
    {
        using EquationEditor editor = Editor("x' + x = e^(-2q)");
        EquationPower power = Assert.IsType<EquationPower>(editor.Document.Root.Items[^1]);

        editor.ShowErrorAt(editor.Text.IndexOf('q', StringComparison.Ordinal));

        Assert.Equal(new EquationCaret(power.Exponent, 2), editor.ErrorPlace);
        RectangleF wave = editor.ErrorBounds;
        using var bitmap = new Bitmap(editor.Width, editor.Height);
        editor.DrawToBitmap(bitmap, new Rectangle(Point.Empty, editor.Size));
        bool red = false;
        for (int x = (int)wave.Left; x <= (int)wave.Right && !red; x++)
        {
            for (int y = (int)wave.Top; y <= (int)Math.Ceiling(wave.Bottom) && !red; y++)
            {
                Color c = bitmap.GetPixel(x, y);
                red = c.R > 150 && c.G < 120 && c.B < 120;
            }
        }

        Assert.True(red, "No red wave under the exponent.");
    }

    [Fact]
    public void AnErrorAfterASpace_IsUnderTheSecondEqualSign()
    {
        using EquationEditor editor = Editor("x' + x == 0");

        editor.ShowErrorAt(8);

        Assert.Equal(new EquationCaret(editor.Document.Root, 8), editor.ErrorPlace);
        Assert.Equal('=', Assert.IsType<EquationSymbol>(editor.Document.Root.Items[8]).Value);
    }

    [Fact]
    public void GoToError_PutsTheCaretThere_AndAChangeTakesTheWaveAway()
    {
        using EquationEditor editor = Editor("x' + x = (1)/(2a)");
        EquationFraction fraction = Assert.IsType<EquationFraction>(editor.Document.Root.Items[^1]);
        editor.ShowErrorAt(editor.Text.IndexOf('a', StringComparison.Ordinal));

        editor.GoToError();

        Assert.Equal(new EquationCaret(fraction.Denominator, 1), editor.Document.Caret);
        editor.Document.Type('b');
        Assert.Null(editor.ErrorPlace);
        Assert.Equal(RectangleF.Empty, editor.ErrorBounds);
    }
}
