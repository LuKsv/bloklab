using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

public class SignalTestTests
{
    private const string Branching = "wejścia: U\nwyjścia: Y1, Y2\nU -> P1\nP1 -> G1 -> Y1\nP1 -> H1 -> Y2\n";

    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private static string Id(Diagram diagram, string name) => diagram.Elements.First(e => e.Name == name).Id;

    private static Diagram Reconnect(Diagram diagram, params (string From, string To)[] remove)
    {
        Diagram result = diagram;
        foreach ((string from, string to) in remove)
        {
            result = result.Disconnect(result.Wires.First(w => w.From.ElementId == Id(result, from) && w.To.ElementId == Id(result, to)).Id);
        }

        return result;
    }

    // The branch moved behind G1 without any compensating block.
    private static Diagram BranchMovedBehindBlock(Diagram before)
    {
        Diagram d = Reconnect(before, ("U", "P1"), ("P1", "G1"), ("G1", "Y1"));
        return d.Connect(PortRef.Out(Id(d, "U")), PortRef.In(Id(d, "G1")))
            .Connect(PortRef.Out(Id(d, "G1")), PortRef.In(Id(d, "P1")))
            .Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "Y1")));
    }

    [Fact]
    public void SameDiagram_ChangesNothing()
    {
        Diagram diagram = Parse(Branching);

        SignalTestResult result = SignalTest.Run(diagram, diagram);

        Assert.True(result.IsUnchanged);
        Assert.Null(result.First);
    }

    [Fact]
    public void BranchMovedWithoutCompensation_PointsAtTheBranchSignalFirst()
    {
        Diagram before = Parse(Branching);

        SignalTestResult result = SignalTest.Run(before, BranchMovedBehindBlock(before));

        Assert.False(result.IsUnchanged);
        Assert.Equal("P1", result.First!.ElementName);
        Assert.Equal(RationalFunction.One, result.First.Before);
        Assert.Equal(RationalFunction.Of(new Symbol("G1")), result.First.After);
        Assert.Contains(result.Changes, change => change.ElementName == "H1");
        Assert.DoesNotContain(result.Changes, change => change.ElementName is "U" or "G1");
    }

    [Fact]
    public void ChangedBlockName_ChangesEverythingBehindIt_FirstIsTheBlock()
    {
        Diagram before = Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");
        Diagram after = before.ReplaceElement(((BlockElement)before.Elements.First(e => e.Name == "G2")) with { Name = "G3" });

        SignalTestResult result = SignalTest.Run(before, after);

        Assert.Equal("G2", result.First!.ElementName);
        Assert.Single(result.Changes);
    }
}
