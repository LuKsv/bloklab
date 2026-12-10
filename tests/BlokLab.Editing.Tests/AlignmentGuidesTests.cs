using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing.Tests;

/// <summary>EDI-031: the guide lines and the pull towards equal centres while dragging.</summary>
public sealed class AlignmentGuidesTests
{
    private static Element Block(string name, int x, int y) => new BlockElement(string.Empty, name, new GridPoint(x, y), null, Orientation.Right);

    private static (Diagram Diagram, string Moving) Pair(GridPoint moving, GridPoint other)
    {
        Diagram diagram = Diagram.Empty.AddElement(Block("G1", other.X, other.Y)).AddElement(Block("G2", moving.X, moving.Y));
        return (diagram, diagram.FindByName("G2")!.Id);
    }

    private static AlignmentResult Find((Diagram Diagram, string Moving) pair, GridPoint offset) =>
        AlignmentGuides.Find(pair.Diagram, new HashSet<string> { pair.Moving }, offset);

    [Fact]
    public void CentresAlreadyEqual_NoAdjustment_ButBothGuides()
    {
        // Two normal blocks (6 x 4) at the same y, 20 apart: the horizontal guide through their centres.
        AlignmentResult result = Find(Pair(new GridPoint(20, 0), new GridPoint(0, 0)), default);

        Assert.Equal(default, result.Adjustment);
        AlignmentGuide guide = Assert.Single(result.Guides, g => !g.Vertical);
        Assert.Equal(2d, guide.Position);
        Assert.Equal(0, guide.Start);
        Assert.Equal(26, guide.End);
    }

    [Fact]
    public void CloseButNotEqual_PullsIntoLine()
    {
        // The dragged block is dropped one unit lower than the other: it is pulled up by one.
        AlignmentResult result = Find(Pair(new GridPoint(20, 0), new GridPoint(0, 0)), new GridPoint(0, 1));

        Assert.Equal(new GridPoint(0, -1), result.Adjustment);
        Assert.Contains(result.Guides, g => !g.Vertical && g.Position == 2d);
    }

    [Fact]
    public void FartherThanReach_DoesNothing()
    {
        AlignmentResult result = Find(Pair(new GridPoint(20, 0), new GridPoint(0, 0)), new GridPoint(0, 2));

        Assert.Equal(default, result.Adjustment);
        Assert.Empty(result.Guides);
    }

    [Fact]
    public void VerticalAlignment_PullsInXAndDrawsAVerticalLine()
    {
        AlignmentResult result = Find(Pair(new GridPoint(1, 10), new GridPoint(0, 0)), default);

        Assert.Equal(new GridPoint(-1, 0), result.Adjustment);
        AlignmentGuide guide = Assert.Single(result.Guides);
        Assert.True(guide.Vertical);
        Assert.Equal(3d, guide.Position);
        Assert.Equal(0, guide.Start);
        Assert.Equal(14, guide.End);
    }

    [Fact]
    public void CentresWithOddDifference_CannotLineUpOnTheGrid()
    {
        // An input (3 wide) next to a block (6 wide): centres differ by a half unit, so there is nothing to snap to.
        Diagram diagram = Diagram.Empty.AddElement(Block("G1", 0, 0)).AddElement(new InputElement(string.Empty, "U", new GridPoint(1, 10)));
        string moving = diagram.FindByName("U")!.Id;

        AlignmentResult result = AlignmentGuides.Find(diagram, new HashSet<string> { moving }, default);

        Assert.Equal(default, result.Adjustment);
        Assert.DoesNotContain(result.Guides, g => g.Vertical);
    }

    [Fact]
    public void NothingElseOnTheCanvas_NoGuides()
    {
        Diagram diagram = Diagram.Empty.AddElement(Block("G1", 0, 0));

        AlignmentResult result = AlignmentGuides.Find(diagram, new HashSet<string> { diagram.Elements[0].Id }, default);

        Assert.Equal(AlignmentResult.None, result);
    }

    [Fact]
    public void ElementsThatAreDraggedTogether_DoNotGuideEachOther()
    {
        Diagram diagram = Diagram.Empty.AddElement(Block("G1", 0, 0)).AddElement(Block("G2", 10, 0));
        HashSet<string> both = [.. diagram.Elements.Select(e => e.Id)];

        AlignmentResult result = AlignmentGuides.Find(diagram, both, new GridPoint(0, 1));

        Assert.Equal(AlignmentResult.None, result);
    }

    [Fact]
    public void ClosestAlignmentWins_AndTheResultIsDeterministic()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(Block("G1", 0, 0))
            .AddElement(Block("G3", 40, 1))
            .AddElement(Block("G2", 20, 0));
        string moving = diagram.FindByName("G2")!.Id;
        HashSet<string> set = [moving];

        AlignmentResult first = AlignmentGuides.Find(diagram, set, new GridPoint(0, 0));
        AlignmentResult second = AlignmentGuides.Find(diagram, set, new GridPoint(0, 0));

        Assert.Equal(default, first.Adjustment); // equal to G1 already, G3 is one unit away: the exact one wins
        Assert.Equal(first.Guides.ToArray(), second.Guides.ToArray());
    }
}
