using BlokLab.Editing.Equations;

namespace BlokLab.Editing.Tests.Equations;

/// <summary>
/// New lines in the main row (Shift+Enter, LDZ-036): a system and its conditions one under another; for the parser a new
/// line is a semicolon, or a space after a comma or a semicolon.
/// </summary>
public sealed class EquationDocumentLinesTests
{
    [Fact]
    public void ANewLine_IsASemicolonForTheParser()
    {
        var document = new EquationDocument();
        document.TypeText("x' = y");

        Assert.True(document.NewLine());
        document.TypeText("y' = -x");

        Assert.Equal(2, document.LineCount);
        Assert.Equal("x' = y;y' = -x", document.ToText());
    }

    [Theory]
    [InlineData("x(0) = 1,\ny(0) = 0", "x(0) = 1, y(0) = 0")]
    [InlineData("x(0) = 1;\ny(0) = 0", "x(0) = 1; y(0) = 0")]
    [InlineData("x' = y\r\ny' = -x", "x' = y;y' = -x")]
    [InlineData("\nx' = y", " x' = y")]
    public void ALoadedText_KeepsItsLines(string text, string parsed)
    {
        var document = new EquationDocument();

        document.Load(text);

        Assert.Equal(2, document.LineCount);
        Assert.Equal(parsed, document.ToText());
    }

    [Fact]
    public void InAFraction_ThereIsNoNewLine()
    {
        var document = new EquationDocument();
        document.TypeText("1/s");
        document.MoveLeft();

        Assert.NotSame(document.Root, document.Caret.Row);
        Assert.False(document.NewLine());
        Assert.Equal(1, document.LineCount);
    }

    [Fact]
    public void ANewLine_IsUndone_AndStartsTheConditions()
    {
        var document = new EquationDocument();
        document.TypeText("x' + x = 0");
        document.NewLine();
        document.TypeText("x(0) = 1");

        Assert.Equal(10, document.ConditionsStart());
        Assert.True(document.Undo());
        Assert.True(document.Undo());

        Assert.Equal("x' + x = 0", document.ToText());
        Assert.Equal(1, document.LineCount);
    }
}
