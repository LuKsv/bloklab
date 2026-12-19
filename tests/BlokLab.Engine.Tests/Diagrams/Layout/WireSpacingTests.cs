using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tests.Diagrams.Reduction;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

/// <summary>
/// Wires of different signals keep at least half a grid cell (one grid unit) apart: they never touch, end in one point or
/// end on each other; the inputs of a sum that share a side stand at different points of it.
/// </summary>
public class WireSpacingTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    private static Diagram Load(string file) =>
        AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));

    // The signal a wire carries: the output port it comes from, followed back through branch points.
    private static PortRef Signal(Diagram diagram, Wire wire)
    {
        Wire current = wire;
        for (int guard = 0; guard < diagram.Wires.Length && diagram.Elements.First(e => e.Id == current.From.ElementId) is BranchElement; guard++)
        {
            Wire? feeding = diagram.Wires.FirstOrDefault(other => other.To.ElementId == current.From.ElementId);
            if (feeding is null)
            {
                break;
            }

            current = feeding;
        }

        return current.From;
    }

    private static bool OnSegment(GridPoint point, GridPoint a, GridPoint b) =>
        (a.X == b.X && point.X == a.X && point.Y >= Math.Min(a.Y, b.Y) && point.Y <= Math.Max(a.Y, b.Y))
        || (a.Y == b.Y && point.Y == a.Y && point.X >= Math.Min(a.X, b.X) && point.X <= Math.Max(a.X, b.X));

    /// <summary>The places where a wire ends on (or in the same point as) a wire of another signal.</summary>
    internal static IEnumerable<string> Problems(Diagram diagram)
    {
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        Wire[] wires = [.. diagram.Wires];
        foreach (Wire wire in wires)
        {
            GridPoint end = routes[wire.Id][^1];
            foreach (Wire other in wires.Where(other => other.Id != wire.Id && Signal(diagram, other) != Signal(diagram, wire)))
            {
                ImmutableArray<GridPoint> route = routes[other.Id];
                for (int k = 0; k + 1 < route.Length; k++)
                {
                    if (OnSegment(end, route[k], route[k + 1]))
                    {
                        yield return $"{wire.Id} ends on {other.Id} at {end}";
                        break;
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WiresOfDifferentSignals_DoNotMeet_InTheStartLayout(string file)
    {
        Assert.Empty(Problems(Load(file)));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WiresOfDifferentSignals_DoNotMeet_InTheShownSteps(string file)
    {
        Diagram diagram = Load(file);
        List<string> problems = [];
        foreach (DiagramExpectation pair in diagram.Expectations)
        {
            int number = 0;
            foreach (ReductionStep step in ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ClearerLayout = true }).Steps)
            {
                number++;
                problems.AddRange(Problems(step.After.Diagram).Select(problem => $"{pair.OutputName}/{pair.InputName} krok {number}: {problem}"));
            }
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void InputsOfASumOnOneSide_StandAtDifferentPoints()
    {
        Diagram diagram = Load("31-sumator-trzy-wejscia.blok");
        SumElement sum = diagram.Elements.OfType<SumElement>().Single(s => s.Inputs.Length == 4);
        ElementGeometry geometry = new(sum);
        GridPoint[] points = [.. sum.Ports().Select(port => geometry.PortPosition(port.Reference))];

        Assert.Equal(points.Length, points.Distinct().Count());
    }
}
