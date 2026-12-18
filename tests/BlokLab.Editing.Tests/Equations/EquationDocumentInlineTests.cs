using BlokLab.Editing.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>Backspace at the start of a filled numerator or exponent: first the whole element is selected, then written inline.</summary>
public sealed class EquationDocumentInlineTests
{
    private static EquationDocument Loaded(string text)
    {
        var document = new EquationDocument();
        document.Load(text);
        return document;
    }

    private static void ToStartOf(EquationDocument document, EquationRow row) => document.MoveTo(new EquationCaret(row, 0));

    [Fact]
    public void TheFirstBackspace_SelectsTheFraction_TheSecondWritesItInOneLine()
    {
        EquationDocument document = Loaded("x' + (x + 1)/(s + 2) = 0");
        EquationFraction fraction = document.Root.Items.OfType<EquationFraction>().Single();
        ToStartOf(document, fraction.Numerator);

        document.Backspace();

        int position = document.Root.IndexOf(fraction);
        Assert.Equal(new EquationSelection(document.Root, position, position + 1), document.Selection);
        Assert.Contains(fraction, document.Root.Items);

        document.Backspace();

        Assert.DoesNotContain(document.Root.Items, item => item is EquationFraction);
        Assert.Equal("x' + (x + 1)/(s + 2) = 0", document.ToText());
        Assert.Equal("x' + (x + 1)/(s + 2) = 0", string.Concat(document.Root.Items.Cast<EquationSymbol>().Select(symbol => symbol.Value)));
        Assert.Equal(new EquationCaret(document.Root, position), document.Caret);
    }

    [Fact]
    public void ASimpleFraction_IsWrittenWithoutParentheses()
    {
        EquationDocument document = Loaded("2x/3");
        ToStartOf(document, document.Root.Items.OfType<EquationFraction>().Single().Numerator);

        document.Backspace();
        document.Backspace();

        Assert.Equal("2x/3", string.Concat(document.Root.Items.Cast<EquationSymbol>().Select(symbol => symbol.Value)));
    }

    [Fact]
    public void AnExponent_IsWrittenInOneLine()
    {
        EquationDocument document = Loaded("e^(-2t) + 1");
        EquationPower power = document.Root.Items.OfType<EquationPower>().Single();
        ToStartOf(document, power.Exponent);

        document.Backspace();
        Assert.Equal(1, document.Selection?.Length);
        document.Backspace();

        Assert.DoesNotContain(document.Root.Items, item => item is EquationPower);
        Assert.Equal("e^(-2t) + 1", string.Concat(document.Root.Items.Cast<EquationSymbol>().Select(symbol => symbol.Value)));
    }

    [Fact]
    public void Undo_BringsTheFractionBack()
    {
        EquationDocument document = Loaded("x' = (x + 1)/(s + 2)");
        ToStartOf(document, document.Root.Items.OfType<EquationFraction>().Single().Numerator);
        document.Backspace();
        document.Backspace();
        Assert.DoesNotContain(document.Root.Items, item => item is EquationFraction);

        Assert.True(document.Undo());

        EquationFraction back = document.Root.Items.OfType<EquationFraction>().Single();
        Assert.Equal("x + 1", string.Concat(back.Numerator.Items.Cast<EquationSymbol>().Select(symbol => symbol.Value)));
        Assert.Equal("x' = (x + 1)/(s + 2)", document.ToText());
    }

    [Fact]
    public void AnotherKey_AfterTheFirstBackspace_DoesNotWriteInline()
    {
        EquationDocument document = Loaded("1/s + x");
        EquationFraction fraction = document.Root.Items.OfType<EquationFraction>().Single();
        ToStartOf(document, fraction.Numerator);
        document.Backspace();

        EquationSelection selected = document.Selection!.Value;

        // Selecting it again (a click, a drag) is not the second Backspace: the fraction is deleted as any selection.
        document.MoveEnd();
        document.Select(selected);
        document.Backspace();

        Assert.DoesNotContain(fraction, document.Root.Items);
        Assert.DoesNotContain(document.Root.Items, item => item is EquationSymbol { Value: '/' });
    }

    [Fact]
    public void AnEmptyFraction_IsStillDeletedAtOnce()
    {
        var document = new EquationDocument();
        document.Type('/');

        document.Backspace();

        Assert.True(document.IsEmpty);
    }
}
