using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class ElementGeometryTests
{
    [Theory]
    [InlineData(Orientation.Right, 6, 4, 10, 22, 16, 22)]
    [InlineData(Orientation.Left, 6, 4, 16, 22, 10, 22)]
    [InlineData(Orientation.Up, 4, 6, 12, 26, 12, 20)]
    [InlineData(Orientation.Down, 4, 6, 12, 20, 12, 26)]
    public void BlockGeometry_UsesOrientedBoundsAndPorts(
        Orientation orientation,
        int width,
        int height,
        int inputX,
        int inputY,
        int outputX,
        int outputY)
    {
        BlockElement block = new("e1", "G1", new GridPoint(10, 20), null, orientation);
        ElementGeometry geometry = new(block);

        Assert.Equal(new GridRectangle(10, 20, width, height), geometry.Bounds);
        Assert.Equal(new GridPoint(10 + (width / 2), 20 + (height / 2)), geometry.Center);
        Assert.Equal(new GridPoint(inputX, inputY), geometry.PortPosition(PortRef.In("e1")));
        Assert.Equal(new GridPoint(outputX, outputY), geometry.PortPosition(PortRef.Out("e1")));
    }

    [Theory]
    [InlineData(Orientation.Right, Side.Right, 12, 21)]
    [InlineData(Orientation.Left, Side.Left, 10, 21)]
    [InlineData(Orientation.Up, Side.Top, 11, 20)]
    [InlineData(Orientation.Down, Side.Bottom, 11, 22)]
    public void SumGeometry_PlacesOutputOnOrientedSide(Orientation orientation, Side outputSide, int outputX, int outputY)
    {
        SumElement sum = new("e1", "S1", new GridPoint(10, 20), [new(Sign.Plus, Side.Left)], orientation);
        ElementGeometry geometry = new(sum);

        Assert.Equal(new GridRectangle(10, 20, 2, 2), geometry.Bounds);
        Assert.Equal(new GridPoint(11, 21), geometry.Center);
        Assert.Equal(new GridPoint(outputX, outputY), geometry.PortPosition(PortRef.Out("e1")));
        Assert.Equal(outputSide, Assert.Single(geometry.Ports, port => port.Reference.Direction == PortDirection.Output).Side);
    }

    [Fact]
    public void EveryElementKind_HasExpectedBoundsAndPortPositions()
    {
        ImmutableArray<Element> elements =
        [
            new InputElement("in", "U", new GridPoint(10, 20)),
            new OutputElement("out", "Y", new GridPoint(10, 20)),
            new SumElement("sum", "S1", new GridPoint(10, 20), [new(Sign.Minus, Side.Top), new(Sign.Plus, Side.Bottom)], Orientation.Right),
            new BranchElement("branch", "P1", new GridPoint(10, 20)),
        ];
        GridRectangle[] expectedBounds =
        [
            new(10, 20, 3, 2),
            new(10, 20, 3, 2),
            new(10, 20, 2, 2),
            new(10, 20, 0, 0),
        ];
        GridPoint[][] expectedPorts =
        [
            [new(13, 21)],
            [new(10, 21)],
            [new(11, 20), new(11, 22), new(12, 21)],
            [new(10, 20), new(10, 20)],
        ];

        for (int index = 0; index < elements.Length; index++)
        {
            ElementGeometry geometry = new(elements[index]);

            Assert.Equal(expectedBounds[index], geometry.Bounds);
            Assert.Equal(expectedPorts[index], geometry.Ports.Select(port => geometry.PortPosition(port.Reference)));
        }
    }

    [Fact]
    public void PortPosition_RejectsAReferenceFromAnotherElement()
    {
        ElementGeometry geometry = new(new InputElement("e1", "U", default));

        ArgumentException exception = Assert.Throws<ArgumentException>(() => geometry.PortPosition(PortRef.Out("e2")));

        Assert.Contains("Port nie należy do tego elementu", exception.Message, StringComparison.Ordinal);
    }
}
