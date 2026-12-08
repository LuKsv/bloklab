using BlokLab.Editing;
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class DiagramWireViewTests : BunitContext
{
    public DiagramWireViewTests() => Services.AddSingleton(Ui.EditorTexts).AddScoped<EditorState>();

    [Fact]
    public void Render_FeedbackFromReversedBlock_UsesRouterPathAndArrowAtInput()
    {
        BlockElement block = new("feedback", "H1", new GridPoint(10, 2), null, Orientation.Left);
        SumElement sum = new("sum", "S1", new GridPoint(2, 2), [new(Sign.Minus, Side.Left)], Orientation.Right);
        Diagram diagram = Diagram.Empty.AddElement(block).AddElement(sum)
            .Connect(PortRef.Out(block.Id), PortRef.In(sum.Id));
        Wire wire = Assert.Single(diagram.Wires);
        string expected = string.Join(" ", WireRouter.Route(diagram, wire)
            .Select((point, index) => $"{(index == 0 ? "M" : "L")} {point.X} {point.Y}"));

        IRenderedComponent<DiagramWireView> view = Render<DiagramWireView>(parameters => parameters
            .Add(item => item.Diagram, diagram)
            .Add(item => item.Wire, wire));

        Assert.Equal(expected, view.Find("path.diagram-wire").GetAttribute("d"));
        Assert.Equal(wire.Id, view.Find("path.diagram-wire").GetAttribute("data-wire-id"));
        Assert.Equal("url(#diagram-arrow)", view.Find("path.diagram-wire").GetAttribute("marker-end"));
        Assert.Contains("L 8 4", expected, StringComparison.Ordinal);
        Assert.Contains("L 8 6", expected, StringComparison.Ordinal);
    }

    [Fact]
    public void Route_CouplingBelowMainLine_DoesNotCrossBlocks()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("input", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("sum", "S1", new GridPoint(2, 0), [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("main", "G1", new GridPoint(6, -1), null, Orientation.Right))
            .AddElement(new BranchElement("branch", "P1", new GridPoint(28, 1)))
            .AddElement(new BlockElement("feedback", "H1", new GridPoint(20, 6), null, Orientation.Left))
            .AddElement(new OutputElement("output", "Y", new GridPoint(32, 0)));
        diagram = diagram.Connect(PortRef.Out("input"), PortRef.In("sum", 0));
        diagram = diagram.Connect(PortRef.Out("sum"), PortRef.In("main"));
        diagram = diagram.Connect(PortRef.Out("main"), PortRef.In("branch"));
        diagram = diagram.Connect(PortRef.Out("branch"), PortRef.In("output"));
        diagram = diagram.Connect(PortRef.Out("branch"), PortRef.In("feedback"));
        diagram = diagram.Connect(PortRef.Out("feedback"), PortRef.In("sum", 1));

        foreach (Wire wire in diagram.Wires)
        {
            ImmutableArray<GridPoint> route = WireRouter.Route(diagram, wire);
            foreach (BlockElement block in diagram.Elements.OfType<BlockElement>())
            {
                GridRectangle bounds = new ElementGeometry(block).Bounds;
                Assert.All(route.Zip(route.Skip(1)), segment => Assert.False(
                    IntersectsInterior(segment.First, segment.Second, bounds),
                    $"Przewód {wire.Id} przecina blok {block.Name}: {segment.First}–{segment.Second}."));
            }
        }

        ImmutableArray<GridPoint> feedbackRoute = WireRouter.Route(diagram, diagram.Wires[^1]);
        // From the reversed block below the sum straight into its bottom input: an L, no detour.
        Assert.Equal([new GridPoint(20, 8), new GridPoint(3, 8), new GridPoint(3, 2)], feedbackRoute);
    }

    private static bool IntersectsInterior(GridPoint start, GridPoint end, GridRectangle bounds)
    {
        if (start.Y == end.Y)
        {
            return start.Y > bounds.Y && start.Y < bounds.Bottom
                && Math.Max(Math.Min(start.X, end.X), bounds.X) < Math.Min(Math.Max(start.X, end.X), bounds.Right);
        }

        return start.X > bounds.X && start.X < bounds.Right
            && Math.Max(Math.Min(start.Y, end.Y), bounds.Y) < Math.Min(Math.Max(start.Y, end.Y), bounds.Bottom);
    }
}
