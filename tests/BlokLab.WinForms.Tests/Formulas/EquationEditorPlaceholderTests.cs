using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The hint of the empty field is seen also when the field has the caret, as when the window opens.</summary>
public class EquationEditorPlaceholderTests
{
    private static int MutedPixels(EquationEditor editor)
    {
        using var bitmap = new Bitmap(editor.Width, editor.Height);
        editor.DrawToBitmap(bitmap, new Rectangle(Point.Empty, editor.Size));
        int count = 0;
        for (int x = editor.Width / 6; x < editor.Width * 5 / 6; x++)
        {
            for (int y = 4; y < editor.Height - 4; y++)
            {
                Color pixel = bitmap.GetPixel(x, y);
                if (pixel.R < 200 && pixel.G < 200 && pixel.B < 200)
                {
                    count++;
                }
            }
        }

        return count;
    }

    [Fact]
    public void AnEmptyField_WithTheCaret_ShowsTheHint()
    {
        using var form = new Form { ClientSize = new Size(500, 100) };
        var editor = new EquationEditor { Location = new Point(10, 10), Size = new Size(460, 60), Font = new Font("Segoe UI", 12F), Placeholder = Ui.LaplaceEquationPlaceholder };
        editor.ApplyTheme(Theme.Light);
        form.Controls.Add(editor);
        form.Show();
        editor.Focus();

        Assert.True(editor.Focused);
        Assert.True(editor.ShowsPlaceholder);
        Assert.True(MutedPixels(editor) > 50, "The hint is not on the picture of the focused empty field.");

        editor.Document.Type('x');
        Assert.False(editor.ShowsPlaceholder);
    }

    [Fact]
    public void WithoutAHint_AnEmptyFieldIsBlank()
    {
        using var editor = new EquationEditor { Size = new Size(460, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);

        Assert.False(editor.ShowsPlaceholder);
        Assert.Equal(0, MutedPixels(editor));
    }
}
