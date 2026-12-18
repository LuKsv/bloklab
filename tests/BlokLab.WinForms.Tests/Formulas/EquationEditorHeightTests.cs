using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>The field keeps its height at the first fraction, so the hint, the preview and the conditions below do not jump.</summary>
public class EquationEditorHeightTests
{
    private static int HeightOf(string text)
    {
        using var editor = new EquationEditor { Width = 480, Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        return editor.Height;
    }

    [Theory]
    [InlineData("x' + x = 1/2")]
    [InlineData("x' + x = 1/s^2")]
    [InlineData("y = (s + 1)/(s^2 + 4)")]
    [InlineData("x' + x = e^(-2t)")]
    public void OneFraction_KeepsTheHeightOfTheEmptyField(string text) =>
        Assert.Equal(HeightOf(""), HeightOf(text));

    [Fact]
    public void AFractionInAFraction_MakesTheFieldGrow()
    {
        var editor = new EquationEditor { Width = 480, Font = new Font("Segoe UI", 12F) };
        using (editor)
        {
            int empty = HeightOf("");
            editor.InsertFraction();
            editor.InsertFraction();

            Assert.True(editor.Height > empty, $"{editor.Height} vs {empty}");
        }
    }
}
