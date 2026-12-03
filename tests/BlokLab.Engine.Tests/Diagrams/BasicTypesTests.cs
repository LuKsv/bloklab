using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class BasicTypesTests
{
    [Fact]
    public void GridPoint_EqualByValue_SameHash()
    {
        var a = new GridPoint(3, -2);
        var b = new GridPoint(3, -2);

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, new GridPoint(-2, 3));
        Assert.NotEqual(a, new GridPoint(3, 2));
    }

    [Fact]
    public void GridPoint_DefaultIsOrigin()
    {
        Assert.Equal(new GridPoint(0, 0), default);
    }

    [Fact]
    public void GridPoints_WorkAsSetAndDictionaryKeys()
    {
        var set = new HashSet<GridPoint> { new(1, 2), new(1, 2), new(2, 1) };

        Assert.Equal(2, set.Count);
        Assert.Contains(new GridPoint(2, 1), set);
    }

    [Theory]
    [InlineData(Orientation.Right, Orientation.Left)]
    [InlineData(Orientation.Left, Orientation.Right)]
    [InlineData(Orientation.Up, Orientation.Down)]
    [InlineData(Orientation.Down, Orientation.Up)]
    public void Flip_ReversesTheSignalDirection(Orientation orientation, Orientation flipped)
    {
        Assert.Equal(flipped, orientation.Flip());
    }

    [Fact]
    public void Flip_Twice_IsTheSame_ForEveryOrientation()
    {
        Assert.All(Enum.GetValues<Orientation>(), o =>
        {
            Assert.Equal(o, o.Flip().Flip());
            Assert.NotEqual(o, o.Flip());
        });
    }

    [Fact]
    public void Flip_UnknownValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((Orientation)42).Flip());
    }

    [Fact]
    public void Orientation_DefaultIsRight()
    {
        Assert.Equal(Orientation.Right, default(Orientation));
    }

    [Fact]
    public void Enums_HaveExactlyTheValuesOfTheModel()
    {
        Assert.Equal([Orientation.Right, Orientation.Left, Orientation.Up, Orientation.Down], Enum.GetValues<Orientation>());
        Assert.Equal([Sign.Plus, Sign.Minus], Enum.GetValues<Sign>());
        Assert.Equal([Side.Left, Side.Top, Side.Bottom, Side.Right], Enum.GetValues<Side>());
        Assert.Equal([PortDirection.Input, PortDirection.Output], Enum.GetValues<PortDirection>());
    }

    [Fact]
    public void PortRef_EqualByValue_SameHash()
    {
        var a = new PortRef("e7", PortDirection.Input, 1);
        var b = PortRef.In("e7", 1);

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, PortRef.Out("e7", 1));
        Assert.NotEqual(a, PortRef.In("e7", 0));
        Assert.NotEqual(a, PortRef.In("e8", 1));
    }

    [Fact]
    public void PortRef_ElementIdIsCaseSensitive()
    {
        Assert.NotEqual(PortRef.Out("e1"), PortRef.Out("E1"));
    }

    [Fact]
    public void PortRef_Helpers_DefaultToTheFirstPort()
    {
        Assert.Equal(new PortRef("e1", PortDirection.Input, 0), PortRef.In("e1"));
        Assert.Equal(new PortRef("e1", PortDirection.Output, 0), PortRef.Out("e1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void PortRef_WithoutElement_IsRejected(string? id)
    {
        Assert.Throws<ArgumentException>(() => new PortRef(id!, PortDirection.Input, 0));
    }

    [Fact]
    public void PortRef_NegativeIndex_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PortRef.In("e1", -1));
    }

    [Fact]
    public void PortRef_ToString_IsShortAndReadable()
    {
        Assert.Equal("e3.in1", PortRef.In("e3", 1).ToString());
        Assert.Equal("e3.out0", PortRef.Out("e3").ToString());
    }
}
