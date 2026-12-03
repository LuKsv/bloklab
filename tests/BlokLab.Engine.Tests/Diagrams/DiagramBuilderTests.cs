using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramBuilderTests
{
    [Fact]
    public void Build_Example01_MatchesDiagramBuiltWithDiagramApi()
    {
        Diagram actual = new DiagramBuilder()
            .Input("U").Sum("S1").Block("G1").Branch("P1").Output("Y")
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Connect("P1", "H1")
            .Connect("H1", "S1", Sign.Minus)
            .Build();

        AssertStructure(Example01(), actual);
    }

    [Fact]
    public void Build_Example06_InsertsPickoffForMultipleDestinations()
    {
        Diagram actual = new DiagramBuilder()
            .Input("U").Sum("S1").Block("G1").Sum("S2").Block("G2").Branch("P1")
            .Output("Y").Output("E")
            .Add(new InputElement("", "Z", default))
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Connect("Z", "S2")
            .Connect("S1", "E")
            .Connect("P1", "H1")
            .Connect("H1", "S1", Sign.Minus)
            .Build();

        AssertStructure(Example06(), actual);
        Assert.Equal("P2", actual.Elements.Single(element => element is BranchElement && element.Name != "P1").Name);
        Assert.Equal(["U", "S1", "P2"], actual.Elements.Take(3).Select(element => element.Name));
    }

    [Fact]
    public void Build_Example07_MatchesDiagramBuiltWithDiagramApi()
    {
        Diagram actual = new DiagramBuilder()
            .Input("U").Sum("S1").Sum("S2").Block("G1").Sum("S3").Block("G2")
            .Branch("P1").Block("G3").Branch("P2").Output("Y")
            .Add(new BlockElement("", "H1", default, null, Orientation.Left))
            .Add(new BlockElement("", "H2", default, null, Orientation.Left))
            .Connect("P1", "H1")
            .Connect("H1", "S2")
            .Connect("P2", "H2")
            .Connect("H2", "S3", Sign.Minus)
            .Connect("P2", "S1", Sign.Minus)
            .Build();

        AssertStructure(Example07(), actual);
    }

    [Fact]
    public void Connect_AutomaticallyBranchesARepeatedSource()
    {
        Diagram diagram = new DiagramBuilder()
            .Input("U").Block("G1").Output("Y").Output("Z")
            .Connect("U", "Z")
            .Build();

        BranchElement branch = Assert.IsType<BranchElement>(diagram.Elements[1]);
        Assert.Equal("P1", branch.Name);
        Assert.Equal(["G1", "Z"], diagram.Successors(branch.Id).Select(element => element.Name));
        Assert.Equal("P1", diagram.Elements[1].Name);
    }

    [Fact]
    public void Connect_SummingJunctionUsesAnUnusedInputBeforeAddingOne()
    {
        Diagram diagram = new DiagramBuilder()
            .Input("U").Sum("S1").Output("Y")
            .Add(new InputElement("", "Z", default))
            .Connect("Z", "S1", Sign.Minus)
            .Build();

        SumElement sum = Assert.IsType<SumElement>(diagram.FindByName("S1"));
        Assert.Equal(2, sum.Inputs.Length);
        Assert.Equal(Sign.Minus, sum.Inputs[1].Sign);
        Assert.Equal(Side.Bottom, sum.Inputs[1].Side);
        Assert.Equal("Z", diagram.SignalSource(sum.Id, 1)!.Name);
    }

    private static void AssertStructure(Diagram expected, Diagram actual)
    {
        Assert.Equal(
            expected.Elements.Select(ElementKey).Order(StringComparer.Ordinal),
            actual.Elements.Select(ElementKey).Order(StringComparer.Ordinal));
        Assert.Equal(
            expected.Wires.Select(wire => WireKey(expected, wire)).Order(StringComparer.Ordinal),
            actual.Wires.Select(wire => WireKey(actual, wire)).Order(StringComparer.Ordinal));
    }

    private static string ElementKey(Element element) => element switch
    {
        InputElement input => $"Input|{input.Name}",
        OutputElement output => $"Output|{output.Name}",
        BlockElement block => $"Block|{block.Name}|{block.Value}|{block.Orientation}",
        BranchElement branch => $"Branch|{branch.Name}",
        SumElement sum => $"Sum|{sum.Name}|{sum.Orientation}|{string.Join(',', sum.Inputs.Select(input => $"{input.Sign}:{input.Side}"))}",
        _ => throw new InvalidOperationException($"Unknown element type {element.GetType().Name}."),
    };

    private static string WireKey(Diagram diagram, Wire wire) =>
        $"{diagram.Elements.Single(element => element.Id == wire.From.ElementId).Name}:{wire.From.Index}"
        + $">{diagram.Elements.Single(element => element.Id == wire.To.ElementId).Name}:{wire.To.Index}";

    private static Diagram Example01() => Diagram.Empty
        .AddElement(new InputElement("e1", "U", default))
        .AddElement(new SumElement("e2", "S1", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
        .AddElement(new BlockElement("e3", "G1", default, null, Orientation.Right))
        .AddElement(new BranchElement("e4", "P1", default))
        .AddElement(new OutputElement("e5", "Y", default))
        .AddElement(new BlockElement("e6", "H1", default, null, Orientation.Left))
        .Connect(PortRef.Out("e1"), PortRef.In("e2", 0))
        .Connect(PortRef.Out("e2"), PortRef.In("e3"))
        .Connect(PortRef.Out("e3"), PortRef.In("e4"))
        .Connect(PortRef.Out("e4"), PortRef.In("e5"))
        .Connect(PortRef.Out("e4"), PortRef.In("e6"))
        .Connect(PortRef.Out("e6"), PortRef.In("e2", 1));

    private static Diagram Example06() => Diagram.Empty
        .AddElement(new InputElement("e1", "U", default))
        .AddElement(new SumElement("e2", "S1", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
        .AddElement(new BranchElement("e3", "P2", default))
        .AddElement(new BlockElement("e4", "G1", default, null, Orientation.Right))
        .AddElement(new SumElement("e5", "S2", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right))
        .AddElement(new BlockElement("e6", "G2", default, null, Orientation.Right))
        .AddElement(new BranchElement("e7", "P1", default))
        .AddElement(new OutputElement("e8", "Y", default))
        .AddElement(new OutputElement("e9", "E", default))
        .AddElement(new InputElement("e10", "Z", default))
        .AddElement(new BlockElement("e11", "H1", default, null, Orientation.Left))
        .Connect(PortRef.Out("e1"), PortRef.In("e2", 0))
        .Connect(PortRef.Out("e2"), PortRef.In("e3"))
        .Connect(PortRef.Out("e3"), PortRef.In("e4"))
        .Connect(PortRef.Out("e4"), PortRef.In("e5", 0))
        .Connect(PortRef.Out("e5"), PortRef.In("e6"))
        .Connect(PortRef.Out("e6"), PortRef.In("e7"))
        .Connect(PortRef.Out("e7"), PortRef.In("e8"))
        .Connect(PortRef.Out("e10"), PortRef.In("e5", 1))
        .Connect(PortRef.Out("e3"), PortRef.In("e9"))
        .Connect(PortRef.Out("e7"), PortRef.In("e11"))
        .Connect(PortRef.Out("e11"), PortRef.In("e2", 1));

    private static Diagram Example07() => Diagram.Empty
        .AddElement(new InputElement("e1", "U", default))
        .AddElement(new SumElement("e2", "S1", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
        .AddElement(new SumElement("e3", "S2", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Bottom)], Orientation.Right))
        .AddElement(new BlockElement("e4", "G1", default, null, Orientation.Right))
        .AddElement(new SumElement("e5", "S3", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
        .AddElement(new BlockElement("e6", "G2", default, null, Orientation.Right))
        .AddElement(new BranchElement("e7", "P1", default))
        .AddElement(new BlockElement("e8", "G3", default, null, Orientation.Right))
        .AddElement(new BranchElement("e9", "P2", default))
        .AddElement(new OutputElement("e10", "Y", default))
        .AddElement(new BlockElement("e11", "H1", default, null, Orientation.Left))
        .AddElement(new BlockElement("e12", "H2", default, null, Orientation.Left))
        .Connect(PortRef.Out("e1"), PortRef.In("e2", 0))
        .Connect(PortRef.Out("e2"), PortRef.In("e3", 0))
        .Connect(PortRef.Out("e3"), PortRef.In("e4"))
        .Connect(PortRef.Out("e4"), PortRef.In("e5", 0))
        .Connect(PortRef.Out("e5"), PortRef.In("e6"))
        .Connect(PortRef.Out("e6"), PortRef.In("e7"))
        .Connect(PortRef.Out("e7"), PortRef.In("e8"))
        .Connect(PortRef.Out("e8"), PortRef.In("e9"))
        .Connect(PortRef.Out("e9"), PortRef.In("e10"))
        .Connect(PortRef.Out("e7"), PortRef.In("e11"))
        .Connect(PortRef.Out("e11"), PortRef.In("e3", 1))
        .Connect(PortRef.Out("e9"), PortRef.In("e12"))
        .Connect(PortRef.Out("e12"), PortRef.In("e5", 1))
        .Connect(PortRef.Out("e9"), PortRef.In("e2", 1));
}
