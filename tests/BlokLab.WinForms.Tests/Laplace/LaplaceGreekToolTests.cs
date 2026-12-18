using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The toolbox has sinh, cosh and the list „α β …” of the other Greek letters, each with its keyboard name.</summary>
public class LaplaceGreekToolTests
{
    [Fact]
    public void TheList_HasEveryLetter_WithItsKeyboardName()
    {
        using LaplaceForm form = new(Theme.Light);

        ToolStripMenuItem[] items = [.. form.GreekMenu.Items.OfType<ToolStripMenuItem>()];

        Assert.Equal(LaplaceForm.MoreGreekLetters, items.Select(item => (char)item.Tag!));
        Assert.Contains(items, item => item.Text!.StartsWith('ζ') && item.Text.Contains(@"\zeta", StringComparison.Ordinal));
        Assert.Contains(items, item => item.Text!.StartsWith('Ω') && item.Text.Contains(@"\Omega", StringComparison.Ordinal));
    }

    [Fact]
    public void AnItemOfTheList_InsertsItsLetter_AndTheEquationSolves()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + ";
        ToolStripMenuItem zeta = form.GreekMenu.Items.OfType<ToolStripMenuItem>().Single(item => (char)item.Tag! == 'ζ');

        zeta.PerformClick();
        foreach (char key in "x = 0, x(0) = 1")
        {
            form.EquationBox.Document.Type(key);
        }

        Assert.Equal("x' + ζx = 0, x(0) = 1", form.EquationText);
        Assert.True(form.Solve(), form.Problem);
    }

    [Theory]
    [InlineData("sinh", "sinh()")]
    [InlineData("cosh", "cosh()")]
    public void TheHyperbolicButtons_InsertTheFunction(string text, string inserted)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "";
        Button button = form.Tools.Single(tool => tool.Button.Text == text).Button;

        form.UseTool(button);

        Assert.Equal(inserted, form.EquationText);
        Assert.False(string.IsNullOrEmpty(button.AccessibleDescription));
    }
}
