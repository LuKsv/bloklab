using BlokLab.Editing.Equations;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The fields of the conditions are small equation fields: a fraction with a bar, parameters, Enter solves, Tab goes on.</summary>
public class LaplaceConditionEditorTests
{
    [Fact]
    public void AFractionTypedInAField_HasABar_AndIsSolved()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0";
        EquationEditor field = Assert.IsType<EquationEditor>(form.ConditionBoxes[0]);

        foreach (char key in "1/2")
        {
            field.Document.Type(key);
        }

        Assert.IsType<EquationFraction>(Assert.Single(field.Document.Root.Items));
        Assert.True(form.Solve(), form.Problem);
        Assert.Contains(form.SolutionTexts, text => text == "x(t) = 1/2*e^(-t)");
    }

    [Fact]
    public void AParameterInAField_StaysInTheResult()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 0";
        form.ConditionBoxes[0].Text = "A";

        Assert.True(form.Solve(), form.Problem);
        Assert.Contains(form.SolutionTexts, text => text == "x(t) = A*e^(-t)");
    }

    [Fact]
    public void AConditionMovedFromTheEquation_IsAFractionInTheField()
    {
        using LaplaceForm form = new(Theme.Light);

        form.EquationText = "x' + x = 0, x(0) = 3/4";

        Assert.IsType<EquationFraction>(Assert.Single(form.ConditionBoxes[0].Document.Root.Items));
    }

    // The active control inside the split containers of the window.
    private static Control? Innermost(ContainerControl container)
    {
        Control? active = container.ActiveControl;
        while (active is ContainerControl inner && inner.ActiveControl is { } deeper)
        {
            active = deeper;
        }

        return active;
    }

    [Fact]
    public void Enter_Solves_AndTabGoesToTheNextField()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        form.EquationText = "x'' + x = 0";
        EquationEditor first = form.ConditionBoxes[0];
        first.Text = "1";
        form.ActiveControl = first;

        // Tab is left to the window, which moves on to the next field (the window need not be in front for this).
        Assert.False(first.KeepsKey(Keys.Tab));
        Assert.True(first.KeepsKey(Keys.Enter));
        form.SelectNextControl(first, forward: true, tabStopOnly: true, nested: true, wrap: true);
        Assert.Same(form.ConditionBoxes[1], Innermost(form));

        form.ConditionBoxes[1].PressKey(Keys.Enter);
        Assert.NotNull(form.LastSolution);
    }
}
