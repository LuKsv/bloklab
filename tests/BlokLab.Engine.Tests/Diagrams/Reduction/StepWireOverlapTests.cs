using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>Main drawing rule: in every step no wire lies on another wire and no wire runs through an element.</summary>
public class StepWireOverlapTests(ITestOutputHelper output)
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryStep_HasNoWireOnAnotherWire(string file)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", file))));
        List<string> problems = [];
        foreach (DiagramExpectation pair in diagram.Expectations)
        {
            ReductionResult result = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName);
            int number = 0;
            foreach (ReductionStep step in result.Steps)
            {
                number++;
                foreach (string problem in Problems(step.Before.Diagram).Concat(Problems(step.After.Diagram)).Distinct())
                {
                    problems.Add($"{file} {pair.OutputName}/{pair.InputName} step {number} {step.RuleId}: {problem}");
                }
            }
        }

        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
    }

    // edges: also a wire along the edge of a block it does not connect, or through the name written above it
    // (checked on the pictures the program shows).
    internal static IEnumerable<string> Problems(Diagram diagram, bool edges = false)
    {
        ImmutableDictionary<string, ImmutableArray<GridPoint>> routes = WireRouter.RouteAll(diagram);
        Wire[] wires = [.. diagram.Wires];
        for (int i = 0; i < wires.Length; i++)
        {
            for (int j = i + 1; j < wires.Length; j++)
            {
                // Wires from one port carry one signal and share the way to their branch.
                if (wires[i].From == wires[j].From)
                {
                    continue;
                }

                if (RouteGeometry.Overlap(routes[wires[i].Id], routes[wires[j].Id]))
                {
                    yield return $"wires {wires[i].Id} and {wires[j].Id} overlap";
                }
            }
        }

        ElementGeometry[] elements = [.. diagram.Elements.Where(e => e is not BranchElement).Select(e => new ElementGeometry(e))];
        foreach (Wire wire in wires)
        {
            ImmutableArray<GridPoint> route = routes[wire.Id];
            for (int k = 0; k + 1 < route.Length; k++)
            {
                foreach (ElementGeometry element in elements)
                {
                    if (RouteGeometry.SegmentCrossesInterior(route[k], route[k + 1], element.Bounds))
                    {
                        yield return $"wire {wire.Id} runs through an element";
                    }
                    else if (edges && element.Element is BlockElement && element.Element.Id != wire.From.ElementId && element.Element.Id != wire.To.ElementId
                        && RouteGeometry.SegmentRunsAlongEdge(route[k], route[k + 1], element.Bounds))
                    {
                        yield return $"wire {wire.Id} runs along the edge of {element.Element.Name}";
                    }
                    else if (edges && element.NameBounds is { } name && element.Element.Id != wire.From.ElementId && element.Element.Id != wire.To.ElementId
                        && RouteGeometry.SegmentCrossesInterior(route[k], route[k + 1], name))
                    {
                        yield return $"wire {wire.Id} crosses the name of {element.Element.Name}";
                    }
                }
            }
        }
    }
}
