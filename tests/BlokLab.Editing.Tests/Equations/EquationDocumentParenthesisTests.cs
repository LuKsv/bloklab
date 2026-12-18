using BlokLab.Editing.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>„(” brings its „)”, a typed „)” steps over it, Backspace removes an empty pair; pasted text is left as it is.</summary>
public sealed class EquationDocumentParenthesisTests
{
    private static EquationDocument Typed(string keys)
    {
        var document = new EquationDocument();
        foreach (char key in keys)
        {
            document.Type(key);
        }

        return document;
    }

    [Fact]
    public void AnOpeningParenthesis_BringsTheClosingOne_WithTheCaretInside()
    {
        EquationDocument document = Typed("sin(");

        Assert.Equal("sin()", document.ToText());
        Assert.Equal(new EquationCaret(document.Root, 4), document.Caret);
    }

    [Fact]
    public void TypingSinOf3t_GivesExactlyOnePair()
    {
        Assert.Equal("sin(3t)", Typed("sin(3t)").ToText());
        Assert.Equal("x' + 2sin(3t) = cos(t)", Typed("x' + 2sin(3t) = cos(t)").ToText());
    }

    [Fact]
    public void WithoutTheClosingKey_TheEquationIsStillClosed()
    {
        Assert.Equal("x' = sin(3t)", Typed("x' = sin(3t").ToText());
    }

    [Fact]
    public void NestedParentheses_AreTypedAsOnPaper()
    {
        Assert.Equal("((x + 1)(x + 2))", Typed("((x + 1)(x + 2))").ToText());
    }

    [Fact]
    public void BeforeAWord_TheParenthesisIsNotClosed()
    {
        EquationDocument document = Typed("x + 1");
        document.MoveHome();

        document.Type('(');

        Assert.Equal("(x + 1", document.ToText());
    }

    [Fact]
    public void Backspace_AfterAnEmptyPair_RemovesBoth()
    {
        EquationDocument document = Typed("e^t + (");

        document.Backspace();

        Assert.Equal("e^(t) + ", document.ToText());
    }

    [Fact]
    public void ASelection_IsPutInParentheses()
    {
        EquationDocument document = Typed("2x + 1");
        document.Select(new EquationSelection(document.Root, 0, document.Root.Items.Count));

        document.Type('(');

        Assert.Equal("(2x + 1)", document.ToText());
    }

    [Fact]
    public void PastedText_IsNotCorrected()
    {
        var document = new EquationDocument();
        document.TypeText("(()");

        Assert.Equal("(()", document.ToText());

        document.Load("x(()");
        Assert.Equal("x(()", document.ToText());
    }
}
