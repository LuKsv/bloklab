using BlokLab.Editing.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>Where the conditions after the equation start, and cutting them off as one step of undo.</summary>
public sealed class EquationDocumentConditionsTests
{
    [Theory]
    [InlineData("x' + x = 0, x(0) = 1", 10)]
    [InlineData("x' + x = 0; x(0) = 1", 10)]
    [InlineData("x' + x = f(1, 2)", null)]
    [InlineData("x' + x = 0", null)]
    public void TheConditions_StartAtTheFirstCommaOutsideParentheses(string text, int? start)
    {
        var document = new EquationDocument();
        document.Load(text);

        Assert.Equal(start, document.ConditionsStart());
    }

    [Fact]
    public void RemovingTheEnd_DropsTheSpacesBefore_AndIsUndone()
    {
        var document = new EquationDocument();
        document.Load("x' + x = 0 , x(0) = 1");

        document.RemoveEndFrom(document.ConditionsStart()!.Value);

        Assert.Equal("x' + x = 0", document.ToText());
        Assert.True(document.Undo());
        Assert.Equal("x' + x = 0 , x(0) = 1", document.ToText());
    }
}
