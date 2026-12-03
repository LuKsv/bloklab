using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class ElementPortsTests
{
    [Fact]
    public void InputElement_HasOneOutputOnTheRight()
    {
        ElementPort port = Assert.Single(new InputElement("e1", "U", default).Ports());

        Assert.Equal(PortRef.Out("e1"), port.Reference);
        Assert.Equal(Side.Right, port.Side);
    }

    [Fact]
    public void OutputElement_HasOneInputOnTheLeft()
    {
        ElementPort port = Assert.Single(new OutputElement("e1", "Y", default).Ports());

        Assert.Equal(PortRef.In("e1"), port.Reference);
        Assert.Equal(Side.Left, port.Side);
    }

    [Theory]
    [InlineData(Orientation.Right, Side.Left, Side.Right)]
    [InlineData(Orientation.Left, Side.Right, Side.Left)]
    [InlineData(Orientation.Up, Side.Bottom, Side.Top)]
    [InlineData(Orientation.Down, Side.Top, Side.Bottom)]
    public void BlockElement_HasInputAndOutputOnSignalFlowSides(Orientation orientation, Side input, Side output)
    {
        ElementPort[] ports = [.. new BlockElement("e1", "G1", default, null, orientation).Ports()];

        Assert.Equal(
            [new ElementPort(PortRef.In("e1"), input), new ElementPort(PortRef.Out("e1"), output)],
            ports);
    }

    [Theory]
    [InlineData(Orientation.Right, Side.Right)]
    [InlineData(Orientation.Left, Side.Left)]
    [InlineData(Orientation.Up, Side.Top)]
    [InlineData(Orientation.Down, Side.Bottom)]
    public void SumElement_KeepsInputOrderAndUsesOrientationForOutput(Orientation orientation, Side output)
    {
        SumInput[] inputs = [new(Sign.Minus, Side.Bottom), new(Sign.Plus, Side.Top)];
        SumElement sum = new("e1", "S1", default, ImmutableArray.Create(inputs), orientation);
        ElementPort[] ports = [.. sum.Ports()];

        Assert.Equal(
            [
                new ElementPort(PortRef.In("e1", 0), Side.Bottom),
                new ElementPort(PortRef.In("e1", 1), Side.Top),
                new ElementPort(PortRef.Out("e1"), output),
            ],
            ports);
    }

    [Fact]
    public void BranchElement_HasOneInputAndOneOutput()
    {
        Assert.Equal(
            [new ElementPort(PortRef.In("e1"), Side.Left), new ElementPort(PortRef.Out("e1"), Side.Right)],
            new BranchElement("e1", "P1", default).Ports());
    }
}
