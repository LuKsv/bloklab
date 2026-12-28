using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The look and accessibility of the section (LDZ-027): the dark and the high contrast palette colour the window, every
/// formula of the steps has its spoken words for screen readers, Tab goes through the fields in order, and at 150 % and
/// 200 % no button text is cut.
/// </summary>
public class LaplaceAccessibilityTests
{
    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Descendants(child)));

    public static TheoryData<string> Palettes() => ["dark", "contrast"];

    private static ThemePalette PaletteOf(string name) => name == "dark" ? Theme.Dark : Theme.HighContrastPalette();

    [Theory]
    [MemberData(nameof(Palettes))]
    public void ThePalette_ColoursTheWindowAndTheSteps(string name)
    {
        ThemePalette palette = PaletteOf(name);
        using LaplaceForm form = new(palette);
        form.EquationText = "y'' + 4y' + 13y = 0";
        form.ConditionBoxes[0].Text = "1";

        Assert.True(form.Solve());

        Assert.Equal(palette.Bg, form.BackColor);
        Assert.Equal(palette.Text, form.EquationBox.ForeColor);
        Assert.Equal(palette.Surface, form.ConditionBoxes[0].BackColor);
        Assert.All(Descendants(form).OfType<MathView>(), view => Assert.Equal(palette.Text, view.ForeColor));
    }

    [Fact]
    public void TheHighContrastPalette_IsMarkedSo()
    {
        Assert.True(Theme.HighContrastPalette().HighContrast);
        Assert.True(Theme.Resolve(ThemeMode.Light, systemPrefersDark: false, highContrast: true).HighContrast);
    }

    [Fact]
    public void EveryFormulaOfTheSteps_IsReadAsSpokenWords()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "y'' + 4y' + 13y = 0";
        form.ConditionBoxes[0].Text = "1";

        Assert.True(form.Solve());

        MathView[] formulas = [.. Descendants(form).OfType<MathView>().Where(view => view.Node is not null)];
        Assert.NotEmpty(formulas);
        Assert.All(formulas, view => Assert.False(string.IsNullOrWhiteSpace(view.AccessibleName)));
        Assert.All(formulas, view => Assert.DoesNotContain("^", view.AccessibleName!, StringComparison.Ordinal));
        Assert.Contains(formulas, view => view.AccessibleName!.Contains("y bis plus cztery y prim plus trzynaście y równa się zero", StringComparison.Ordinal));
        Assert.Contains(formulas, view => view.AccessibleName!.StartsWith("y od t równa się", StringComparison.Ordinal));
    }

    [Fact]
    public void Tab_GoesFromTheEquationThroughTheConditionsToSolve()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "y'' + 4y' + 13y = 0";
        List<Control> order = [];
        Control? next = form.EquationBox;
        while (next is not null && order.Count < 200)
        {
            order.Add(next);
            next = form.GetNextControl(next, forward: true);
        }

        int equation = order.IndexOf(form.EquationBox);
        int first = order.IndexOf(form.ConditionBoxes[0]);
        int second = order.IndexOf(form.ConditionBoxes[1]);
        int solve = order.IndexOf(form.SolveButton);

        Assert.True(equation < first && first < second && second < solve, string.Join(", ", order.Select(control => control.Name)));
        Assert.All(order.Where(control => control.TabStop && control is not Panel and not Form), control => Assert.False(string.IsNullOrWhiteSpace(control.AccessibleName), control.Name));
    }

    [Theory]
    [InlineData(1.5F)]
    [InlineData(2F)]
    public void AtAHigherScale_NoButtonTextIsCut(float factor)
    {
        using LaplaceForm form = new(Theme.Light);
        form.Font = new Font(form.Font.FontFamily, form.Font.SizeInPoints * factor);
        form.Scale(new SizeF(factor, factor));
        form.PerformLayout();

        Button[] buttons = [.. Descendants(form).OfType<Button>().Where(button => !string.IsNullOrEmpty(button.Text) && !button.AutoSize)];
        Assert.NotEmpty(buttons);
        Assert.All(buttons, button => Assert.True(
            TextRenderer.MeasureText(button.Text, button.Font).Width <= button.Width,
            $"{button.Name}: „{button.Text}” {TextRenderer.MeasureText(button.Text, button.Font).Width} > {button.Width}"));
    }
}
