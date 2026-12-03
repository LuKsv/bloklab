using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class BlockValuesTests
{
    [Theory]
    [InlineData("1/(s+1)", "1/(s+1)")]
    [InlineData("4", "4")]
    [InlineData("10/(s+1)", "10/(s+1)")]
    public void Parse_ExampleValues_ReturnsExactRationalFunction(string text, string expected)
    {
        Assert.Equal(BlockValues.Parse(expected), BlockValues.Parse(text));
    }

    [Fact]
    public void SymbolsWithoutValues_Example12_ReturnsOnlyUnassignedParameters()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("", "G1", default, "K_p/(s*(s+2))", Orientation.Right))
            .WithValue("K_p", "4");

        Assert.Empty(BlockValues.SymbolsWithoutValues(diagram));
    }

    [Fact]
    public void SymbolsWithoutValues_Example13_FindsBlockParameters()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("", "G1", default, "K/(s+1)", Orientation.Right));

        Assert.Equal([new Symbol("K")], BlockValues.SymbolsWithoutValues(diagram));
    }

    [Fact]
    public void Resolve_Example12_SubstitutesParameter()
    {
        Diagram diagram = Diagram.Empty.WithValue("K_p", "4");
        BlockElement block = new("e1", "G1", default, "K_p/(s*(s+2))", Orientation.Right);

        Assert.Equal(BlockValues.Parse("4/(s*(s+2))"), BlockValues.Resolve(block, diagram));
    }

    [Fact]
    public void Resolve_Example09_SubstitutesNumericBlockParameters()
    {
        Diagram diagram = Diagram.Empty.WithValue("K", "2");
        BlockElement block = new("e1", "G1", default, "K/(s+1)", Orientation.Right);

        Assert.Equal(BlockValues.Parse("2/(s+1)"), BlockValues.Resolve(block, diagram));
    }

    [Fact]
    public void Parse_InvalidExpression_ProvidesPolishFormatError()
    {
        FormatException error = Assert.Throws<FormatException>(() => BlockValues.Parse("1/"));

        Assert.Contains("Wz", error.Message);
    }
}
