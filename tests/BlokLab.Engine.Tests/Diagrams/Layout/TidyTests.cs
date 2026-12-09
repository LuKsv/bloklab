using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public class TidyTests
{
    private static BlockElement Block(string name, int x, int y) => new("", name, new GridPoint(x, y), null, Orientation.Right);

    private static GridRectangle Bounds(Diagram d, string name) => new ElementGeometry(d.FindByName(name)!).Bounds;

    private static bool Overlap(GridRectangle a, GridRectangle b) =>
        a.X < b.Right + Tidy.Gap && b.X < a.Right + Tidy.Gap && a.Y < b.Bottom + Tidy.Gap && b.Y < a.Bottom + Tidy.Gap;

    private static void AssertNoOverlap(Diagram d)
    {
        Element[] solid = [.. d.Elements.Where(e => e is not BranchElement)];
        for (int i = 0; i < solid.Length; i++)
        {
            for (int j = i + 1; j < solid.Length; j++)
            {
                Assert.False(Overlap(new ElementGeometry(solid[i]).Bounds, new ElementGeometry(solid[j]).Bounds), $"{solid[i].Name} / {solid[j].Name}");
            }
        }
    }

    [Fact]
    public void Resolve_NoOverlap_ReturnsTheSameDiagram()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(Block("B", 10, 0));

        Assert.Same(d, Tidy.Resolve(d));
    }

    [Fact]
    public void Resolve_BlocksSideBySide_PushesTheLaterOneRightByTheSmallestDistance()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(Block("B", 4, 0));

        Diagram tidy = Tidy.Resolve(d);

        Assert.Equal(new GridPoint(0, 0), tidy.FindByName("A")!.Position);
        Assert.Equal(new GridPoint(7, 0), tidy.FindByName("B")!.Position); // A ends at 6, plus the gap
    }

    [Fact]
    public void Resolve_BlocksOneAboveTheOther_PushesAlongTheShorterAxis()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(Block("B", 1, 2));

        Diagram tidy = Tidy.Resolve(d);

        Assert.Equal(new GridPoint(1, 5), tidy.FindByName("B")!.Position);
        AssertNoOverlap(tidy);
    }

    [Fact]
    public void Resolve_LaterElementLeftOfTheEarlier_IsPushedLeft()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 10, 0)).AddElement(Block("B", 7, 0));

        Diagram tidy = Tidy.Resolve(d);

        Assert.Equal(new GridPoint(3, 0), tidy.FindByName("B")!.Position);
        Assert.Equal(new GridPoint(10, 0), tidy.FindByName("A")!.Position);
    }

    [Fact]
    public void Resolve_ElementsOnTheSamePlace_AreSeparated()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(Block("B", 0, 0)).AddElement(Block("C", 0, 0));

        Diagram tidy = Tidy.Resolve(d);

        AssertNoOverlap(tidy);
        Assert.Equal(new GridPoint(0, 0), tidy.FindByName("A")!.Position);
    }

    [Fact]
    public void Resolve_ChainOfOverlaps_ResolvesAll_AndKeepsTheOrder()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(Block("B", 5, 0)).AddElement(Block("C", 9, 0)).AddElement(Block("D", 14, 0));

        Diagram tidy = Tidy.Resolve(d);

        AssertNoOverlap(tidy);
        int[] xs = new[] { "A", "B", "C", "D" }.Select(n => tidy.FindByName(n)!.Position.X).ToArray();
        Assert.Equal(xs.Order(), xs);
    }

    [Fact]
    public void Resolve_IsIdempotent_AndKeepsWiresAndNames()
    {
        Diagram d = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");
        d = d.MoveElement(d.FindByName("G2")!.Id, d.FindByName("G1")!.Position);

        Diagram once = Tidy.Resolve(d);

        AssertNoOverlap(once);
        Assert.Same(once, Tidy.Resolve(once));
        Assert.Equal(d.Wires, once.Wires);
        Assert.Equal(d.Elements.Select(e => e.Name), once.Elements.Select(e => e.Name));
    }

    [Fact]
    public void Resolve_PickoffNodesAreNotMoved()
    {
        Diagram d = Diagram.Empty.AddElement(Block("A", 0, 0)).AddElement(new BranchElement("", "P1", new GridPoint(2, 1)));

        Assert.Same(d, Tidy.Resolve(d));
    }

    [Fact]
    public void Resolve_EveryExampleAsArranged_IsAlreadyTidy()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples");
        foreach (string file in Directory.EnumerateFiles(dir, "*.blok"))
        {
            Diagram d = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(file)));

            Assert.True(ReferenceEquals(d, Tidy.Resolve(d)), Path.GetFileName(file));
        }
    }

    [Fact]
    public void Resolve_RandomPlacements_AlwaysEndWithoutOverlap()
    {
        Random random = new(20260101);
        for (int run = 0; run < 40; run++)
        {
            Diagram d = Diagram.Empty;
            for (int i = 0; i < 12; i++)
            {
                d = d.AddElement(Block($"B{i}", random.Next(0, 20), random.Next(0, 12)));
            }

            Diagram tidy = Tidy.Resolve(d);

            try
            {
                AssertNoOverlap(tidy);
            }
            catch (Xunit.Sdk.XunitException)
            {
                throw new Xunit.Sdk.XunitException($"seed 20260101, run {run}");
            }
        }
    }
}
