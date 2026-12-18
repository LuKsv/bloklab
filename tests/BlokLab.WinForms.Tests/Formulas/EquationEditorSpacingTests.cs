using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Typed spaces next to operators take no room: one gap around „+” and „=”, not two; a space between names stays.</summary>
public class EquationEditorSpacingTests
{
    // Where the caret stands at the end of the equation: the width of what is drawn.
    private static float Width(string text)
    {
        using var editor = new EquationEditor { Size = new Size(600, 60), Font = new Font("Segoe UI", 12F) };
        editor.ApplyTheme(Theme.Light);
        editor.Text = text;
        editor.Document.MoveEnd();
        return editor.CaretBounds.X;
    }

    [Theory]
    [InlineData("x + 1", "x+1")]
    [InlineData("x''  +  4x' = 1", "x''+4x'=1")]
    [InlineData("x' + x = 1, x(0) = 2", "x'+x=1,x(0)=2")]
    [InlineData("y = - 2", "y=-2")]
    public void SpacesAroundOperators_DoNotWidenTheEquation(string spaced, string tight) =>
        Assert.Equal(Width(tight), Width(spaced), 0.5F);

    [Fact]
    public void ASpaceBetweenNames_StillMakesAGap_AndManySpacesAreOne()
    {
        Assert.True(Width("K 1(t)") > Width("K1(t)") + 1);
        Assert.Equal(Width("K 1(t)"), Width("K    1(t)"), 0.5F);
    }

    [Fact]
    public void TheTextForTheParser_KeepsTheSpaces()
    {
        using var editor = new EquationEditor();
        editor.Text = "x  +  1";

        Assert.Equal("x  +  1", editor.Text);
    }
}
