using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>Conditions typed after a comma move into their fields and leave the equation; the fields are what is solved.</summary>
public class LaplaceConditionFieldsTests
{
    [Fact]
    public void ConditionsAfterAComma_MoveIntoTheFields_AndLeaveTheEquation()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "x'' + 4x' + 13x = 0, x(0) = 1, x'(0) = 0";

        Assert.Equal("x'' + 4x' + 13x = 0", form.EquationText);
        Assert.Equal(["1", "0"], form.ConditionBoxes.Select(box => box.Text));
    }

    [Fact]
    public void AValueTypedInAField_IsNotOverwritten_AndIsSolved()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0, x(0) = 1";

        form.ConditionBoxes[0].Text = "5";

        Assert.True(form.Solve(), form.Problem);
        Assert.Equal("5", form.ConditionBoxes[0].Text);
        Assert.Contains(form.SolutionTexts, text => text == "x(t) = 5*e^(-t)");
    }

    [Fact]
    public void Undo_BringsTheConditionsBackIntoTheEquation()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0, x(0) = 1";

        Assert.True(form.EquationBox.Document.Undo());

        Assert.Equal("x' + x = 0, x(0) = 1", form.EquationText);
    }

    [Fact]
    public void WhileTyping_TheConditionsStay_UntilTheFieldIsLeftOrSolved()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "";
        foreach (char key in "x' + x = 0, x(0) = 2")
        {
            form.EquationBox.Document.Type(key);
        }

        Assert.Equal("x' + x = 0, x(0) = 2", form.EquationText);

        Assert.True(form.Solve(), form.Problem);
        Assert.Equal("x' + x = 0", form.EquationText);
        Assert.Equal("2", form.ConditionBoxes[0].Text);
        Assert.Contains(form.SolutionTexts, text => text == "x(t) = 2*e^(-t)");
    }

    [Fact]
    public void AnEquationWithoutConditions_IsLeftAsItIs()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "x' + x = sin(t)";

        Assert.False(form.MoveConditionsToFields());
        Assert.Equal("x' + x = sin(t)", form.EquationText);
    }
}
