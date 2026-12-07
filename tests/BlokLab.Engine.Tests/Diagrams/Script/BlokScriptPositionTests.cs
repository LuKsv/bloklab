using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptPositionTests
{
    [Fact]
    public void Parse_PositionsAndOrientations_AppliesToElements()
    {
        Diagram diagram = BlokScriptParser.Parse(
            "inputs: U\noutputs: Y\nsums: S1\nblocks: G1\nU -> S1 -> G1 -> Y\nU -> -S1\n@U -2147483648,3\n@S1 1,2 góra\n@G1 4,5 odwrócony\n@Y 6,7");

        Assert.Equal(new GridPoint(int.MinValue, 3), diagram.FindByName("U")!.Position);
        SumElement sum = Assert.IsType<SumElement>(diagram.FindByName("S1"));
        Assert.Equal(new GridPoint(1, 2), sum.Position);
        Assert.Equal(Orientation.Up, sum.Orientation);
        BlockElement block = Assert.IsType<BlockElement>(diagram.FindByName("G1"));
        Assert.Equal(new GridPoint(4, 5), block.Position);
        Assert.Equal(Orientation.Left, block.Orientation);
        Assert.Equal(new GridPoint(6, 7), diagram.FindByName("Y")!.Position);
    }

    [Fact]
    public void Print_PositionsAndOrientations_RoundTripAndRemainStable()
    {
        Diagram original = BlokScriptParser.Parse(
            "inputs: U\noutputs: Y\nsums: S1\nblocks: G1\nU -> S1 -> G1 -> Y\nU -> -S1\n@U -2147483648,3\n@S1 1,2 góra\n@G1 4,5 odwrócony\n@Y 6,7");

        string printed = BlokScriptPrinter.Print(original);
        Diagram reparsed = BlokScriptParser.Parse(printed);

        Assert.Contains("@G1 4,5 odwrócony", printed);
        Assert.Contains("@S1 1,2 góra", printed);
        Assert.Equal(printed, BlokScriptPrinter.Print(reparsed));
        foreach (Element expected in original.Elements)
        {
            Element actual = Assert.Single(reparsed.Elements, item => item.Name == expected.Name);
            Assert.Equal(expected.Position, actual.Position);
            if (expected is BlockElement expectedBlock && actual is BlockElement actualBlock)
            {
                Assert.Equal(expectedBlock.Orientation, actualBlock.Orientation);
            }
            else if (expected is SumElement expectedSum && actual is SumElement actualSum)
            {
                Assert.Equal(expectedSum.Orientation, actualSum.Orientation);
            }
        }
    }

    [Theory]
    [InlineData("@G1 1.5,2", "liczbami całkowitymi")]
    [InlineData("@G1 1,2\n@G1 3,4", "tylko raz")]
    [InlineData("@X1 1,2", "Nie znaleziono elementu")]
    [InlineData("@U 1,2 góra", "Orientację można podać tylko dla bloku albo sumatora")]
    public void Parse_InvalidPosition_ReportsPolishHint(string position, string expectedMessage)
    {
        FormatException exception = Assert.Throws<FormatException>(() =>
            BlokScriptParser.Parse($"inputs: U\noutputs: Y\nblocks: G1\nU -> G1 -> Y\n{position}"));

        Assert.Contains(expectedMessage, exception.Message);
    }
}
