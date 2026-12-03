using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class DiagramTests
{
    [Fact]
    public void Example01_CanBeBuiltWithThePublicApi()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("e2", "S1", new GridPoint(2, 0),
                [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("e3", "G1", new GridPoint(4, 0), null, Orientation.Right))
            .AddElement(new BranchElement("e4", "P1", new GridPoint(6, 0)))
            .AddElement(new OutputElement("e5", "Y", new GridPoint(8, 0)))
            .AddElement(new BlockElement("e6", "H1", new GridPoint(6, 4), null, Orientation.Left))
            .Connect(PortRef.Out("e1"), PortRef.In("e2", 0))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"))
            .Connect(PortRef.Out("e3"), PortRef.In("e4"))
            .Connect(PortRef.Out("e4"), PortRef.In("e5"))
            .Connect(PortRef.Out("e4"), PortRef.In("e6"))
            .Connect(PortRef.Out("e6"), PortRef.In("e2", 1));

        Assert.Equal(["e1", "e2", "e3", "e4", "e5", "e6"], diagram.Elements.Select(element => element.Id));
        Assert.Equal(["w1", "w2", "w3", "w4", "w5", "w6"], diagram.Wires.Select(wire => wire.Id));
        Assert.Equal(6, diagram.Wires.Length);
    }

    [Fact]
    public void AddElement_WithEmptyId_AssignsNextStableId()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("", "U", default))
            .AddElement(new OutputElement("", "Y", default));

        Assert.Equal(["e1", "e2"], diagram.Elements.Select(element => element.Id));
    }

    [Theory]
    [InlineData(PortDirection.Output, PortDirection.Output)]
    [InlineData(PortDirection.Input, PortDirection.Input)]
    public void Connect_WrongPortDirections_ThrowsPolishMessage(PortDirection fromDirection, PortDirection toDirection)
    {
        Diagram diagram = TwoElements();

        DiagramException error = Assert.Throws<DiagramException>(() =>
            diagram.Connect(new PortRef("e1", fromDirection, 0), new PortRef("e2", toDirection, 0)));

        Assert.Contains("wyjścia", error.Message);
        Assert.Contains("wejścia", error.Message);
    }

    [Fact]
    public void Connect_MissingElement_ThrowsPolishMessage()
    {
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", "U", default));

        DiagramException error = Assert.Throws<DiagramException>(() => diagram.Connect(PortRef.Out("e1"), PortRef.In("e9")));

        Assert.Contains("Nie znaleziono elementu", error.Message);
    }

    [Fact]
    public void Connect_MissingPort_ThrowsPolishMessage()
    {
        Diagram diagram = TwoElements();

        DiagramException error = Assert.Throws<DiagramException>(() => diagram.Connect(PortRef.Out("e1", 1), PortRef.In("e2")));

        Assert.Contains("nie ma wskazanego portu", error.Message);
    }

    [Fact]
    public void Connect_AlreadyConnectedInput_ThrowsPolishMessage()
    {
        Diagram diagram = TwoElements()
            .AddElement(new InputElement("e3", "Z", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));

        DiagramException error = Assert.Throws<DiagramException>(() => diagram.Connect(PortRef.Out("e3"), PortRef.In("e2")));

        Assert.Contains("jest już podłączone", error.Message);
    }

    [Fact]
    public void Connect_NonBranchOutputCannotFanOut()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default))
            .AddElement(new OutputElement("e3", "Z", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));

        DiagramException error = Assert.Throws<DiagramException>(() => diagram.Connect(PortRef.Out("e1"), PortRef.In("e3")));

        Assert.Contains("węzeł zaczepowy", error.Message);
    }

    [Fact]
    public void Connect_BranchOutputCanFanOut()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BranchElement("e2", "P1", default))
            .AddElement(new OutputElement("e3", "Y", default))
            .AddElement(new OutputElement("e4", "Z", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"))
            .Connect(PortRef.Out("e2"), PortRef.In("e4"));

        Assert.Equal(3, diagram.Wires.Length);
        Assert.Equal("w3", diagram.Wires[^1].Id);
    }

    [Fact]
    public void AddElement_DuplicateIdOrName_IsRejected()
    {
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", "U", default));

        Assert.Contains("Id", Assert.Throws<DiagramException>(() =>
            diagram.AddElement(new OutputElement("e1", "Y", default))).Message);
        Assert.Contains("Nazwa", Assert.Throws<DiagramException>(() =>
            diagram.AddElement(new OutputElement("e2", "U", default))).Message);
    }

    [Theory]
    [InlineData("Gp")]
    [InlineData("s")]
    [InlineData("")]
    public void AddElement_InvalidOrReservedName_IsRejected(string name)
    {
        DiagramException error = Assert.Throws<DiagramException>(() =>
            Diagram.Empty.AddElement(new InputElement("e1", name, default)));

        Assert.Contains("Nazwa", error.Message);
    }

    [Fact]
    public void RemoveElement_RemovesItsWiresAndPreservesOtherInsertionOrder()
    {
        Diagram diagram = TwoElements().Connect(PortRef.Out("e1"), PortRef.In("e2"));

        Diagram updated = diagram.RemoveElement("e1");

        Assert.Equal(["e2"], updated.Elements.Select(element => element.Id));
        Assert.Empty(updated.Wires);
        Assert.Equal(2, diagram.Elements.Length);
        Assert.Single(diagram.Wires);
    }

    [Fact]
    public void Disconnect_RemovesWireAndKeepsOriginalDiagramUnchanged()
    {
        Diagram diagram = TwoElements().Connect(PortRef.Out("e1"), PortRef.In("e2"));

        Diagram updated = diagram.Disconnect("w1");

        Assert.Empty(updated.Wires);
        Assert.Single(diagram.Wires);
    }

    [Fact]
    public void MoveElement_ChangesOnlyTheReturnedDiagram()
    {
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", "U", new GridPoint(1, 2)));

        Diagram updated = diagram.MoveElement("e1", new GridPoint(3, 4));

        Assert.Equal(new GridPoint(1, 2), diagram.Elements[0].Position);
        Assert.Equal(new GridPoint(3, 4), updated.Elements[0].Position);
    }

    [Fact]
    public void ReplaceElement_PreservesIdOrderAndConnectedPorts()
    {
        Diagram diagram = TwoElements().Connect(PortRef.Out("e1"), PortRef.In("e2"));

        Diagram updated = diagram.ReplaceElement(new BlockElement("e2", "G1", new GridPoint(4, 5), "1/(s+1)", Orientation.Left));

        Assert.Equal(["e1", "e2"], updated.Elements.Select(element => element.Id));
        Assert.Equal(new GridPoint(4, 5), updated.Elements[1].Position);
        Assert.Single(updated.Wires);
        Assert.IsType<BlockElement>(updated.Elements[1]);
    }

    [Fact]
    public void ReplaceElement_RemovingAConnectedPortIsRejected()
    {
        Diagram diagram = TwoElements().Connect(PortRef.Out("e1"), PortRef.In("e2"));

        DiagramException error = Assert.Throws<DiagramException>(() =>
            diagram.ReplaceElement(new InputElement("e2", "Z", default)));

        Assert.Contains("podłączony przewód", error.Message);
        Assert.IsType<OutputElement>(diagram.Elements[1]);
    }

    [Fact]
    public void ReplaceElement_BranchWithFanOutCannotBecomeRegularBlock()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BranchElement("e2", "P1", default))
            .AddElement(new OutputElement("e3", "Y", default))
            .AddElement(new OutputElement("e4", "Z", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"))
            .Connect(PortRef.Out("e2"), PortRef.In("e4"));

        DiagramException error = Assert.Throws<DiagramException>(() =>
            diagram.ReplaceElement(new BlockElement("e2", "G1", default, null, Orientation.Right)));

        Assert.Contains("więcej niż jeden przewód", error.Message);
        Assert.IsType<BranchElement>(diagram.Elements[1]);
    }

    [Fact]
    public void Rename_ChangesNameWithoutChangingIdAndRejectsDuplicate()
    {
        Diagram diagram = TwoElements();

        Diagram updated = diagram.Rename("e1", "U1");

        Assert.Equal("e1", updated.Elements[0].Id);
        Assert.Equal("U1", updated.Elements[0].Name);
        Assert.Throws<DiagramException>(() => updated.Rename("e1", "Y"));
    }

    [Fact]
    public void MetadataUpdates_AreImmutableAndPreservedByElementChanges()
    {
        Diagram diagram = Diagram.Empty
            .WithTitle("Example")
            .WithValue("K", "5")
            .WithExpectations([new DiagramExpectation("Y", "U", "K")])
            .AddElement(new InputElement("e1", "U", default));

        Assert.Equal("Example", diagram.Title);
        Assert.Equal("5", diagram.Values["K"]);
        Assert.Equal(new DiagramExpectation("Y", "U", "K"), Assert.Single(diagram.Expectations));
        Assert.Empty(Diagram.Empty.Values);
        Assert.Empty(Diagram.Empty.Expectations);
    }

    private static Diagram TwoElements() => Diagram.Empty
        .AddElement(new InputElement("e1", "U", default))
        .AddElement(new OutputElement("e2", "Y", default));
}
