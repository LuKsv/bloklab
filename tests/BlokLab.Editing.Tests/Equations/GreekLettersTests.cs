using BlokLab.Editing.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>Greek letters from the keyboard: <c>\zeta</c> and a space give ζ, <c>omega</c> and a space give ω.</summary>
public sealed class GreekLettersTests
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

    [Theory]
    [InlineData(@"\zeta ", "ζ")]
    [InlineData(@"\mu ", "μ")]
    [InlineData("omega ", "ω")]
    [InlineData(@"\Omega ", "Ω")]
    [InlineData("lambda ", "λ")]
    [InlineData(@"x'' + 2\zeta omega x' + x = 0", "x'' + 2ζωx' + x = 0")]
    public void AName_AndASpace_GiveTheLetter(string keys, string text)
    {
        Assert.Equal(text, Typed(keys).ToText());
    }

    [Theory]
    [InlineData("mu ", "mu ")]
    [InlineData("xomega ", "xomega ")]
    [InlineData(@"\abc ", @"\abc ")]
    public void OtherWords_StayAsTyped(string keys, string text)
    {
        Assert.Equal(text, Typed(keys).ToText());
    }

    [Fact]
    public void TheLetters_AreUnique_AndFoundByName()
    {
        Assert.Equal(GreekLetters.All.Count, GreekLetters.All.Select(entry => entry.Letter).Distinct().Count());
        Assert.Equal('β', GreekLetters.Find("beta", backslash: false));
        Assert.Null(GreekLetters.Find("pi", backslash: false));
        Assert.Equal('π', GreekLetters.Find("pi", backslash: true));
    }

    [Fact]
    public void Undo_BringsTheNameBack()
    {
        EquationDocument document = Typed(@"\zeta");
        document.Type(' ');
        Assert.Equal("ζ", document.ToText());

        document.Undo();

        Assert.Equal(@"\zeta", document.ToText());
    }
}
