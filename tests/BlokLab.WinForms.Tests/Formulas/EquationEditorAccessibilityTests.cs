using BlokLab.Editing.Equations;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>A screen reader hears the equation as on paper and the name of the place of the caret.</summary>
public class EquationEditorAccessibilityTests
{
    [Fact]
    public void TheValue_IsWrittenAsOnPaper_WithoutTheParenthesesOfTheParser()
    {
        using var editor = new EquationEditor { Text = "x'' + 4x' = (1)/(2) + e^(-t)" };

        string? value = editor.AccessibilityObject.Value;

        Assert.Equal("x'' + 4x' = 1/2 + e^(-t)", value);
        Assert.DoesNotContain(")/(", value, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDescription_NamesThePlaceOfTheCaret()
    {
        using var editor = new EquationEditor { Text = "x' = (1)/(s) + e^(t)", AccessibleDescription = "Opis pola." };
        EquationFraction fraction = editor.Document.Root.Items.OfType<EquationFraction>().Single();
        EquationPower power = editor.Document.Root.Items.OfType<EquationPower>().Single();

        Assert.StartsWith("Kursor: " + Ui.EquationPlaceMain + ".", editor.AccessibilityObject.Description, StringComparison.Ordinal);
        Assert.EndsWith("Opis pola.", editor.AccessibilityObject.Description, StringComparison.Ordinal);

        editor.Document.MoveTo(new EquationCaret(fraction.Numerator, 0));
        Assert.Equal(Ui.EquationPlaceNumerator, editor.CaretPlaceName);
        Assert.Contains(Ui.EquationPlaceNumerator, editor.AccessibilityObject.Description, StringComparison.Ordinal);

        editor.Document.MoveTo(new EquationCaret(fraction.Denominator, 1));
        Assert.Equal(Ui.EquationPlaceDenominator, editor.CaretPlaceName);

        editor.Document.MoveTo(new EquationCaret(power.Exponent, 0));
        Assert.Equal(Ui.EquationPlaceExponent, editor.CaretPlaceName);
    }
}
