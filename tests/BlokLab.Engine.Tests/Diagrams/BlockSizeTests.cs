using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams;

public class BlockSizeTests
{
    private static BlockElement Block(BlockSize size, Orientation orientation = Orientation.Right) =>
        new("e1", "G1", new GridPoint(2, 4), null, orientation, size);

    [Theory]
    [InlineData(BlockSize.Small, 4, 2)]
    [InlineData(BlockSize.Normal, 6, 4)]
    [InlineData(BlockSize.Large, 10, 6)]
    public void Geometry_HasTheSizeOfTheBlock_AndPortsInTheMiddleOfTheSidesOnWholeUnits(BlockSize size, int width, int height)
    {
        ElementGeometry geometry = new(Block(size));

        Assert.Equal((width, height), (geometry.Bounds.Width, geometry.Bounds.Height));
        Assert.Equal(new GridPoint(2, 4 + (height / 2)), geometry.PortPosition(PortRef.In("e1")));
        Assert.Equal(new GridPoint(2 + width, 4 + (height / 2)), geometry.PortPosition(PortRef.Out("e1")));
    }

    [Fact]
    public void VerticalBlock_SwapsWidthAndHeight()
    {
        ElementGeometry geometry = new(Block(BlockSize.Large, Orientation.Down));

        Assert.Equal((6, 10), (geometry.Bounds.Width, geometry.Bounds.Height));
    }

    [Fact]
    public void NewBlock_IsNormal()
    {
        Assert.Equal(BlockSize.Normal, new BlockElement("e1", "G1", default, null, Orientation.Right).Size);
    }

    [Fact]
    public void Json_KeepsTheSize_AndOldFilesWithoutItAreNormal()
    {
        Diagram diagram = Diagram.Empty.AddElement(Block(BlockSize.Large)).AddElement(new BlockElement("e2", "G2", default, null, Orientation.Right));

        string json = DiagramJson.Serialize(diagram);
        Diagram back = DiagramJson.Deserialize(json);

        Assert.Equal(BlockSize.Large, ((BlockElement)back.Elements.Single(e => e.Name == "G1")).Size);
        Assert.Equal(BlockSize.Normal, ((BlockElement)back.Elements.Single(e => e.Name == "G2")).Size);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(json, "\"size\""));
    }

    [Fact]
    public void BlokScript_WritesAndReadsTheSize_AlsoWithAnOrientation()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n@G1 0,0 mały\n@G2 8,0 odwrócony duży\n");

        BlockElement g1 = (BlockElement)diagram.Elements.Single(e => e.Name == "G1");
        BlockElement g2 = (BlockElement)diagram.Elements.Single(e => e.Name == "G2");
        Assert.Equal((BlockSize.Small, Orientation.Right), (g1.Size, g1.Orientation));
        Assert.Equal((BlockSize.Large, Orientation.Left), (g2.Size, g2.Orientation));

        Diagram again = BlokScriptParser.Parse(BlokScriptPrinter.Print(diagram));
        Assert.Equal(diagram.Elements.OfType<BlockElement>().Select(b => b.Size), again.Elements.OfType<BlockElement>().Select(b => b.Size));
        Assert.Contains("@G1 0,0 mały", BlokScriptPrinter.Print(diagram));
        Assert.Contains("@G2 8,0 odwrócony duży", BlokScriptPrinter.Print(diagram));
    }

    [Fact]
    public void BlokScript_SizeOnASumOrTwice_IsAnErrorInPolish()
    {
        FormatException onSum = Assert.Throws<FormatException>(() => BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nsumatory: S1\nU -> S1 -> Y\n@S1 0,0 mały\n"));
        Assert.Contains("tylko dla bloku", onSum.Message, StringComparison.Ordinal);

        Assert.Throws<FormatException>(() => BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n@G1 0,0 mały duży\n"));
    }

    [Theory]
    [InlineData(BlockSize.Small)]
    [InlineData(BlockSize.Large)]
    public void Wires_StillReachThePortsAfterAResize(BlockSize size)
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n@U 0,0\n@G1 8,-1\n@Y 30,0\n");
        BlockElement g1 = (BlockElement)diagram.Elements.Single(e => e.Name == "G1");
        Diagram resized = diagram.ReplaceElement(g1 with { Size = size });

        foreach (Wire wire in resized.Wires)
        {
            var route = WireRouter.Route(resized, wire);
            ElementGeometry from = new(resized.Elements.Single(e => e.Id == wire.From.ElementId));
            ElementGeometry to = new(resized.Elements.Single(e => e.Id == wire.To.ElementId));
            Assert.Equal(from.PortPosition(wire.From), route[0]);
            Assert.Equal(to.PortPosition(wire.To), route[^1]);
        }
    }
}
