using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramQueryTests
{
    [Fact]
    public void Example01_QueriesIncomingOutgoingAndSignalSource()
    {
        Diagram diagram = Example01();

        Assert.Equal("w1", diagram.IncomingWire(PortRef.In("e2", 0))!.Id);
        Assert.Equal(["w3"], diagram.OutgoingWires(PortRef.Out("e3")).Select(wire => wire.Id));
        Assert.Equal("G1", diagram.SignalSource("e5", 0)!.Name);
        Assert.Equal(["U", "H1"], diagram.Predecessors("e2").Select(element => element.Name));
        Assert.Equal(["P1"], diagram.Successors("e3").Select(element => element.Name));
        Assert.Equal("P1", diagram.FindByName("P1")!.Name);
        Assert.Null(diagram.FindByName("p1"));
    }

    [Fact]
    public void Example07_QueriesThroughBranchNodesInStableWireOrder()
    {
        Diagram diagram = Example07();

        Assert.Equal("G3", diagram.SignalSource("e10", 0)!.Name);
        Assert.Equal(["Y", "H2", "S1"], diagram.Successors("e9").Select(element => element.Name));
        Assert.Equal(["G1", "H2"], diagram.Predecessors("e5").Select(element => element.Name));
        Assert.Equal(["w9", "w12", "w14"], diagram.OutgoingWires(PortRef.Out("e9")).Select(wire => wire.Id));
        Assert.Equal("H2", diagram.SignalSource("e5", 1)!.Name);
    }

    [Fact]
    public void SignalSource_UnconnectedInput_ReturnsNull()
    {
        Diagram diagram = Diagram.Empty.AddElement(new SumElement(
            "e1", "S1", default, [new SumInput(Sign.Plus, Side.Left)], Orientation.Right));

        Assert.Null(diagram.SignalSource("e1", 0));
    }

    [Fact]
    public void SignalSource_PickoffOnlyCycle_IsReportedClearly()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BranchElement("e1", "P1", default))
            .AddElement(new BranchElement("e2", "P2", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e1"));

        DiagramException error = Assert.Throws<DiagramException>(() => diagram.SignalSource("e1", 0));

        Assert.Contains("zamknięty łańcuch", error.Message);
    }

    [Fact]
    public void Queries_RejectMissingElementsAndInvalidPorts()
    {
        Diagram diagram = Example01();

        Assert.Contains("Nie znaleziono elementu", Assert.Throws<DiagramException>(() =>
            diagram.IncomingWire(PortRef.In("e99"))).Message);
        Assert.Contains("wyjściowy", Assert.Throws<DiagramException>(() =>
            diagram.IncomingWire(PortRef.Out("e1"))).Message);
        Assert.Contains("portu wyjściowego", Assert.Throws<DiagramException>(() =>
            diagram.OutgoingWires(PortRef.Out("e1", 1))).Message);
        Assert.Contains("Nie znaleziono elementu", Assert.Throws<DiagramException>(() =>
            diagram.Successors("e99")).Message);
        Assert.Contains("Nie znaleziono elementu", Assert.Throws<DiagramException>(() =>
            diagram.Predecessors("e99")).Message);
    }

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

    private static Diagram Example07() => Diagram.Empty
        .AddElement(new InputElement("e1", "U", default))
        .AddElement(new SumElement("e2", "S1", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
        .AddElement(new SumElement("e3", "S2", default,
            [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Plus, Side.Top)], Orientation.Right))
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
