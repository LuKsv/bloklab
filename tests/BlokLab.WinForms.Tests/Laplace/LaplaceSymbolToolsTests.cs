using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The bar of symbols over the task field (LDZ-005): d/dt, δ(t), t, s, 0⁺ and √ next to the older buttons.</summary>
public sealed class LaplaceSymbolToolsTests
{
    private static Button Tool(LaplaceForm form, string text) => form.Tools.Single(tool => tool.Button.Text == text).Button;

    [Theory]
    [InlineData(Ui.LaplaceToolDerivative, "d/dt()")]
    [InlineData(Ui.LaplaceToolDelta, "δ(t)")]
    [InlineData(Ui.LaplaceToolTime, "t")]
    [InlineData(Ui.LaplaceToolS, "s")]
    [InlineData(Ui.LaplaceToolZeroPlus, "0⁺")]
    [InlineData(Ui.LaplaceToolSqrt, "sqrt()")]
    public void InAnEmptyField_TheSymbolIsInserted(string button, string text)
    {
        using LaplaceForm form = new(Theme.Light);

        form.UseTool(Tool(form, button));

        Assert.Equal(text, form.EquationBox.Text);
    }

    [Theory]
    [InlineData(Ui.LaplaceToolDerivative, "d/dt(2)")]
    [InlineData(Ui.LaplaceToolSqrt, "sqrt(2)")]
    public void TheCaret_StaysInTheParentheses(string button, string text)
    {
        using LaplaceForm form = new(Theme.Light);

        form.UseTool(Tool(form, button));
        form.EquationBox.Document.Type('2');

        Assert.Equal(text, form.EquationBox.Text);
    }

    [Theory]
    [InlineData(Ui.LaplaceToolDerivative, "d/dt(x)")]
    [InlineData(Ui.LaplaceToolSqrt, "sqrt(x)")]
    public void ASelectedPart_BecomesTheArgument(string button, string text)
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "x";
        form.EquationBox.Document.SelectAll();

        form.UseTool(Tool(form, button));

        Assert.Equal(text, form.EquationBox.Text);
    }

    [Fact]
    public void EveryNewButton_HasAHintWithTheKeyboard_AndAName()
    {
        using LaplaceForm form = new(Theme.Light);

        foreach (string text in new[] { Ui.LaplaceToolDerivative, Ui.LaplaceToolDelta, Ui.LaplaceToolTime, Ui.LaplaceToolS, Ui.LaplaceToolZeroPlus, Ui.LaplaceToolSqrt })
        {
            Button button = Tool(form, text);
            Assert.Contains("klawiatury", button.AccessibleDescription, StringComparison.Ordinal);
            Assert.Equal(text, button.AccessibleName);
            Assert.Equal(Ui.LaplaceToolboxLabel, button.Parent?.AccessibleName);
        }
    }

    [Fact]
    public void AnEquationWrittenWithTheBar_IsRead()
    {
        using LaplaceForm form = new(Theme.Light);

        form.UseTool(Tool(form, Ui.LaplaceToolDerivative));
        form.EquationBox.Document.Type('x');
        form.EquationBox.Document.MoveRight();
        foreach (char key in "+x=")
        {
            form.EquationBox.Document.Type(key);
        }

        form.UseTool(Tool(form, Ui.LaplaceToolDelta));

        Assert.Equal("d/dt(x)+x=δ(t)", form.EquationBox.Text);
        Assert.Equal("", form.Problem);
    }
}
