using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptParserTests
{
    [Fact]
    public void ParseDeclarations_ReadsTitleAndEveryDeclarationVariant()
    {
        BlokScriptDeclarations parsed = BlokScriptParser.ParseDeclarations(
            "tytuł: Pętla testowa\ninputs: U, Z\nwyjścia: Y\nsumatory: S1\nwęzły: P_a\nblocks: K_p");

        Assert.Equal("Pętla testowa", parsed.Title);
        Assert.Equal(["U", "Z"], parsed.Inputs);
        Assert.Equal(["Y"], parsed.Outputs);
        Assert.Equal(["S1"], parsed.Sums);
        Assert.Equal(["P_a"], parsed.Branches);
        Assert.Equal(["K_p"], parsed.Blocks);
    }

    [Fact]
    public void ParseDeclarations_HandlesMultipleStatementsAndComments()
    {
        BlokScriptDeclarations parsed = BlokScriptParser.ParseDeclarations("title: Zadanie; inputs: U, Z # koniec\noutputs: Y");

        Assert.Equal("Zadanie", parsed.Title);
        Assert.Equal(["U", "Z"], parsed.Inputs);
        Assert.Equal(["Y"], parsed.Outputs);
    }

    [Theory]
    [InlineData("inputs: Gp", "Nazwa")]
    [InlineData("inputs: s", "zarezerwowana")]
    [InlineData("inputs: U, U", "więcej niż raz")]
    [InlineData("outputs U", "dwukropka")]
    [InlineData("blocks:", "co najmniej jedną nazwę")]
    public void ParseDeclarations_InvalidDeclaration_ReportsPositionAndHint(string source, string expectedMessage)
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations(source));

        Assert.Contains("Linia 1", exception.Message);
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void ParseDeclarations_RejectsNameRepeatedAcrossCategories()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations("inputs: G1\nblocks: G1"));

        Assert.Contains("Linia 2", exception.Message);
        Assert.Contains("więcej niż raz", exception.Message);
    }

    [Fact]
    public void ParseDeclarations_RejectsRepeatedDeclarationCategory()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.ParseDeclarations("inputs: U\nwejścia: Z"));

        Assert.Contains("Linia 2", exception.Message);
        Assert.Contains("tylko raz", exception.Message);
    }
}
