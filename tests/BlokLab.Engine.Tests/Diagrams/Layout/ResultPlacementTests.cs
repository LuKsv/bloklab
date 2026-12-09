using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public class ResultPlacementTests
{
    private static BlockElement Block(string id, int x, int y) => new(id, id, new GridPoint(x, y), null, Orientation.Right);

    private static Diagram Row() => Diagram.Empty
        .AddElement(Block("a", 0, 0))
        .AddElement(Block("b", 10, 0))
        .AddElement(new BranchElement("p", "P1", new GridPoint(20, 2)))
        .AddElement(Block("c", 30, 8));

    [Fact]
    public void ReplacementPosition_IsThatOfTheFirstReplacedElement()
    {
        Assert.Equal(new GridPoint(10, 0), ResultPlacement.ReplacementPosition(Row(), ["b", "a"]));
    }

    [Fact]
    public void ReplacementPosition_NothingReplaced_Throws()
    {
        Assert.Throws<ArgumentException>(() => ResultPlacement.ReplacementPosition(Row(), []));
    }

    [Fact]
    public void CompensatorPosition_IsHalfwayBetweenTheBranchAndItsTarget()
    {
        Assert.Equal(new GridPoint(25, 5), ResultPlacement.CompensatorPosition(Row(), "p", "c"));
    }

    [Fact]
    public void SumBeforeBlock_StandsJustBeforeTheBlock_AtItsMiddleHeight()
    {
        Diagram d = Row();

        GridPoint at = ResultPlacement.SumBeforeBlock(d, "b");

        Assert.Equal(new GridPoint(7, 1), at);
        GridRectangle sum = new ElementGeometry(new SumElement("s", "S1", at, ImmutableArray<SumInput>.Empty, Orientation.Right)).Bounds;
        Assert.Equal(7 + 2, sum.Right);
        Assert.Equal(10, sum.Right + Tidy.Gap);
    }

    [Fact]
    public void SumAfterBlock_StandsJustAfterTheBlock()
    {
        Assert.Equal(new GridPoint(17, 1), ResultPlacement.SumAfterBlock(Row(), "b"));
    }

    [Fact]
    public void Place_NewElementOnAnOccupiedSpot_IsAddedAndTidied()
    {
        Diagram d = Row();

        Diagram result = ResultPlacement.Place(d, Block("n", 0, 0), ResultPlacement.ReplacementPosition(d, ["a"]));

        Assert.Equal(d.Elements.Length + 1, result.Elements.Length);
        Element n = result.Elements.Single(e => e.Id == "n");
        Element a = result.Elements.Single(e => e.Id == "a");
        Assert.NotEqual(n.Position, a.Position);
        Assert.Equal(new GridPoint(0, 0), a.Position); // the old one stays, the new one makes way
        Assert.Same(result, Tidy.Resolve(result));
    }

    [Fact]
    public void Place_ExistingElement_IsMoved_AndOthersKeepTheirPlaces()
    {
        Diagram d = Row();

        Diagram result = ResultPlacement.Place(d, d.Elements.Single(e => e.Id == "c"), new GridPoint(30, 20));

        Assert.Equal(new GridPoint(30, 20), result.Elements.Single(e => e.Id == "c").Position);
        Assert.Equal(d.Elements.Length, result.Elements.Length);
        Assert.Equal(new GridPoint(10, 0), result.Elements.Single(e => e.Id == "b").Position);
    }

    [Fact]
    public void UnknownElement_Throws()
    {
        Assert.Throws<ArgumentException>(() => ResultPlacement.SumAfterBlock(Row(), "zzz"));
    }
}
