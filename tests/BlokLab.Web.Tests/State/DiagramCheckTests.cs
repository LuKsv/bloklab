using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class DiagramCheckTests
{
    [Fact]
    public void Of_EmptyDiagram_NoIssuesButCannotSolve()
    {
        DiagramCheck check = DiagramCheck.Of(Diagram.Empty);

        Assert.True(check.IsEmpty);
        Assert.Empty(check.Issues);
        Assert.False(check.CanSolve);
        Assert.Equal(Ui.EditorSolveNeedsDiagram, check.SolveBlockedReason);
    }

    [Fact]
    public void Of_CompleteDiagram_CanSolveWithoutUnconnectedPorts()
    {
        DiagramCheck check = DiagramCheck.Of(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n"));

        Assert.True(check.CanSolve);
        Assert.Null(check.SolveBlockedReason);
        Assert.Empty(check.UnconnectedPorts);
    }

    [Fact]
    public void Of_RemovedWire_ReportsErrorUnconnectedPortsAndReason()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        BlockElement block = diagram.Elements.OfType<BlockElement>().Single();
        Wire input = diagram.Wires.Single(wire => wire.To.ElementId == block.Id);

        DiagramCheck check = DiagramCheck.Of(diagram.Disconnect(input.Id));

        Assert.False(check.CanSolve);
        Assert.True(check.ErrorCount > 0);
        Assert.Contains(PortRef.In(block.Id), check.UnconnectedPorts);
        Assert.Contains(check.Issues, issue => issue.ElementIds.Contains(block.Id));
        Assert.StartsWith("Popraw schemat", check.SolveBlockedReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Of_ErrorsBeforeWarnings()
    {
        // G2's output is unused (warning) and G1 has no input (error).
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", default))
            .AddElement(new BlockElement("g2", "G2", default, null, Orientation.Right))
            .AddElement(new BlockElement("g1", "G1", default, null, Orientation.Right))
            .AddElement(new OutputElement("y", "Y", default))
            .Connect(PortRef.Out("u"), PortRef.In("g2"))
            .Connect(PortRef.Out("g1"), PortRef.In("y"));

        DiagramCheck check = DiagramCheck.Of(diagram);

        Assert.Contains(check.Issues, issue => issue.Severity == IssueSeverity.Warning);
        int firstWarning = check.Issues.ToList().FindIndex(issue => issue.Severity == IssueSeverity.Warning);
        Assert.All(check.Issues.Take(firstWarning), issue => Assert.Equal(IssueSeverity.Error, issue.Severity));
    }
}
