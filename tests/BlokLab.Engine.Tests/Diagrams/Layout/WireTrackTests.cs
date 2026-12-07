using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class WireTrackTests
{
    // Hand-made layouts (LAY-003 comes before AutoLayout): main path in one row with its centre at y = 10,
    // reversed feedback blocks in rows below it.
    private const string Positions03 = """
        @U 0,9
        @S1 6,9
        @G1 11,8
        @S2 20,9
        @G2 25,8
        @P1 34,10
        @G3 37,8
        @P2 46,10
        @Y 49,9
        @H2 25,14 odwrócony
        @H1 25,20 odwrócony
        """;

    private const string Positions07 = """
        @U 0,9
        @S1 6,9
        @S2 11,9
        @G1 15,8
        @S3 24,9
        @G2 28,8
        @P1 37,10
        @G3 40,8
        @P2 49,10
        @Y 52,9
        @H2 40,14 odwrócony
        @H1 21,20 odwrócony
        """;

    [Theory]
    [InlineData("03", Positions03)]
    [InlineData("07", Positions07)]
    public void RouteAll_Examples03And07_NoTwoSignalsShareASegment(string example, string positions)
    {
        Diagram diagram = LoadExample(example, positions);

        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);

        AssertNoOverlaps(diagram, routes);
        Assert.All(routes.Values, AssertOrthogonal);
    }

    [Fact]
    public void RouteAll_Example07_OuterLoopTrackRunsBelowInnerLoops()
    {
        Diagram diagram = LoadExample("07", Positions07);
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);

        int outerTrack = routes[WireBetween(diagram, "P2", "S1").Id].Max(point => point.Y);
        int innerBottom = new[] { "H1", "H2" }.Max(name => new ElementGeometry(diagram.FindByName(name)!).Bounds.Bottom);

        Assert.True(outerTrack > innerBottom, $"Tor P2 → S1 (y = {outerTrack}) powinien biec pod blokami H1 i H2 (y ≤ {innerBottom}).");
    }

    [Fact]
    public void RouteAll_NestedDirectFeedbacks_InnerLoopCloserToMainPathAndNoOverlap()
    {
        Diagram diagram = BlokScriptParser.Parse("""
            wejścia: U
            wyjścia: Y
            U -> S1 -> S2 -> G1 -> P1 -> G2 -> P2 -> Y
            P1 -> -S2
            P2 -> -S1
            @U 0,9
            @S1 5,9
            @S2 9,9
            @G1 13,8
            @P1 22,10
            @G2 25,8
            @P2 34,10
            @Y 37,9
            """);

        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);

        int inner = routes[WireBetween(diagram, "P1", "S2").Id].Max(point => point.Y);
        int outer = routes[WireBetween(diagram, "P2", "S1").Id].Max(point => point.Y);
        Assert.True(inner < outer, $"Pętla wewnętrzna (y = {inner}) powinna być bliżej toru głównego niż zewnętrzna (y = {outer}).");
        AssertNoOverlaps(diagram, routes);
    }

    [Fact]
    public void RouteAll_InputFromTop_TrackRunsAboveMainPath()
    {
        Diagram diagram = BlokScriptParser.Parse("""
            wejścia: U
            wyjścia: Y
            U -> S1 -> G1 -> P1 -> Y
            P1 -> -S1
            @U 0,9
            @S1 5,9 góra
            @G1 9,8
            @P1 18,10
            @Y 21,9
            """);
        SumElement sum = diagram.Elements.OfType<SumElement>().Single();
        diagram = diagram.ReplaceElement(sum with { Inputs = [sum.Inputs[0], sum.Inputs[1] with { Side = Side.Top }] });

        ImmutableArray<GridPoint> route = WireRouter.Route(diagram, WireBetween(diagram, "P1", "S1"));

        Assert.True(route.Min(point => point.Y) < 9, string.Join(" ", route));
        Assert.Equal(new GridPoint(6, 9), route[^1]);
    }

    [Fact]
    public void RouteAll_IsDeterministicAndRouteAgreesWithIt()
    {
        Diagram first = LoadExample("07", Positions07);
        Diagram second = LoadExample("07", Positions07);

        ImmutableDictionary<string, ImmutableArray<GridPoint>> firstRoutes = WireRouter.RouteAll(first);
        ImmutableDictionary<string, ImmutableArray<GridPoint>> secondRoutes = WireRouter.RouteAll(second);

        Assert.Equal(firstRoutes.Keys.Order(StringComparer.Ordinal), secondRoutes.Keys.Order(StringComparer.Ordinal));
        foreach (Wire wire in first.Wires)
        {
            Assert.Equal(firstRoutes[wire.Id], secondRoutes[wire.Id]);
            Assert.Equal(firstRoutes[wire.Id], WireRouter.Route(first, wire));
        }
    }

    [Fact]
    public void RouteGeometry_SimplifyAndOverlap_HandleCollinearAndTouchingSegments()
    {
        Assert.Equal(
            [new GridPoint(0, 0), new GridPoint(4, 0), new GridPoint(4, 3)],
            RouteGeometry.Simplify([new(0, 0), new(2, 0), new(4, 0), new(4, 0), new(4, 3), new(4, 3)]));
        Assert.True(RouteGeometry.SegmentsOverlap(new(0, 0), new(5, 0), new(3, 0), new(8, 0)));
        Assert.False(RouteGeometry.SegmentsOverlap(new(0, 0), new(5, 0), new(5, 0), new(8, 0)));
        Assert.False(RouteGeometry.SegmentsOverlap(new(0, 0), new(5, 0), new(2, -2), new(2, 2)));
        Assert.True(RouteGeometry.SegmentsOverlap(new(1, 0), new(1, 6), new(1, 4), new(1, 2)));
    }

    private static Diagram LoadExample(string number, string positions)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string source = File.ReadAllText(Directory.EnumerateFiles(examples, $"{number}-*.blok").Single());
        return BlokScriptParser.Parse(source + "\n" + positions);
    }

    private static Wire WireBetween(Diagram diagram, string from, string to) =>
        diagram.Wires.Single(wire => wire.From.ElementId == diagram.FindByName(from)!.Id && wire.To.ElementId == diagram.FindByName(to)!.Id);

    private static void AssertNoOverlaps(Diagram diagram, ImmutableDictionary<string, ImmutableArray<GridPoint>> routes)
    {
        string Describe(Wire wire) =>
            $"{diagram.Elements.Single(e => e.Id == wire.From.ElementId).Name} → {diagram.Elements.Single(e => e.Id == wire.To.ElementId).Name}";

        for (int i = 0; i < diagram.Wires.Length; i++)
        {
            for (int j = i + 1; j < diagram.Wires.Length; j++)
            {
                Wire first = diagram.Wires[i];
                Wire second = diagram.Wires[j];
                if (first.From == second.From)
                {
                    continue; // the same signal: wires may share the segment up to their branch point
                }

                Assert.False(
                    RouteGeometry.Overlap(routes[first.Id], routes[second.Id]),
                    $"Przewody {Describe(first)} ({string.Join(" ", routes[first.Id])}) i {Describe(second)} ({string.Join(" ", routes[second.Id])}) leżą na sobie.");
            }
        }
    }

    private static void AssertOrthogonal(ImmutableArray<GridPoint> route) =>
        Assert.All(route.Zip(route.Skip(1)), pair => Assert.True(pair.First.X == pair.Second.X || pair.First.Y == pair.Second.Y));
}
