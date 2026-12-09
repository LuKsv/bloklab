using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

public class StepDiagnoserTests
{
    private const string Branching = "wejścia: U\nwyjścia: Y1, Y2\nU -> P1\nP1 -> G1 -> Y1\nP1 -> H1 -> Y2\n";
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private static string Id(Diagram diagram, string name) => diagram.Elements.First(e => e.Name == name).Id;

    private static Diagram Disconnect(Diagram diagram, string from, string to) =>
        diagram.Disconnect(diagram.Wires.First(w => w.From.ElementId == Id(diagram, from) && w.To.ElementId == Id(diagram, to)).Id);

    // The branch P1 moved behind the block G1 (the second exit still goes to H1).
    private static Diagram MovedBehind(Diagram before)
    {
        Diagram d = Disconnect(Disconnect(Disconnect(before, "U", "P1"), "P1", "G1"), "G1", "Y1");
        return d.Connect(PortRef.Out(Id(d, "U")), PortRef.In(Id(d, "G1")))
            .Connect(PortRef.Out(Id(d, "G1")), PortRef.In(Id(d, "P1")))
            .Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "Y1")));
    }

    // The same, with a compensating block K1 of the given value on the way to H1.
    private static Diagram MovedBehindWithCompensation(Diagram before, string value)
    {
        Diagram d = Disconnect(MovedBehind(before), "P1", "H1");
        d = d.AddElement(new BlockElement(string.Empty, "K1", new GridPoint(0, 0), value, Orientation.Right));
        return d.Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "K1")))
            .Connect(PortRef.Out(Id(d, "K1")), PortRef.In(Id(d, "H1")));
    }

    [Fact]
    public void CorrectStep_IsConfirmed()
    {
        Diagram before = Parse(Branching);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, MovedBehindWithCompensation(before, "1/G1"));

        Assert.True(diagnosis.IsCorrect);
        Assert.Equal(MistakeKind.None, diagnosis.Kind);
        Assert.Null(diagnosis.FirstChanged);
    }

    [Fact]
    public void Mistake1_BranchMovedWithoutCompensation_SuggestsTheCompensatingBlock()
    {
        Diagram before = Parse(Branching);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, MovedBehind(before));

        Assert.Equal(MistakeKind.MissingCompensation, diagnosis.Kind);
        Assert.Equal("1/G1", diagnosis.FixValue);
        Assert.Contains("1/G1", diagnosis.Hint, StringComparison.Ordinal);
        Assert.Equal("P1", diagnosis.FirstChanged!.ElementName);
    }

    [Fact]
    public void Mistake2_InverseCompensation_SaysWhichValueIsRight()
    {
        Diagram before = Parse(Branching);

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, MovedBehindWithCompensation(before, "G1"));

        Assert.Equal(MistakeKind.WrongCompensation, diagnosis.Kind);
        Assert.Equal("1/G1", diagnosis.FixValue);
        Assert.Equal(Id(MovedBehindWithCompensation(before, "G1"), "K1"), diagnosis.ElementId);
    }

    [Fact]
    public void Mistake2_TheOtherWayRound_GInsteadOfInverse()
    {
        // Branch moved before the block G1 (the tap used to be behind it): the right compensation is G1.
        Diagram before = Parse("wejścia: U\nwyjścia: Y1, Y2\nU -> G1 -> P1 -> Y1\nP1 -> H1 -> Y2\n");
        Diagram d = Disconnect(Disconnect(Disconnect(before, "U", "G1"), "G1", "P1"), "P1", "Y1");
        d = d.Connect(PortRef.Out(Id(d, "U")), PortRef.In(Id(d, "P1")))
            .Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "G1")))
            .Connect(PortRef.Out(Id(d, "G1")), PortRef.In(Id(d, "Y1")));
        d = Disconnect(d, "P1", "H1").AddElement(new BlockElement(string.Empty, "K1", new GridPoint(0, 0), "1/G1", Orientation.Right));
        d = d.Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "K1"))).Connect(PortRef.Out(Id(d, "K1")), PortRef.In(Id(d, "H1")));

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, d);

        Assert.Equal(MistakeKind.WrongCompensation, diagnosis.Kind);
        Assert.Equal("G1", diagnosis.FixValue);
    }

    [Fact]
    public void Mistake3_WrongFeedbackSign_PointsAtTheJunction()
    {
        Diagram before = Parse(Loop);
        Diagram after = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> S1\n");
        // Same Ids and names as in "before", only the sign differs.
        SumElement sum = before.Elements.OfType<SumElement>().Single();
        after = before.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(1, sum.Inputs[1] with { Sign = Sign.Plus }) });

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, after);

        Assert.Equal(MistakeKind.WrongSign, diagnosis.Kind);
        Assert.Equal(sum.Id, diagnosis.ElementId);
        Assert.Contains("S1", diagnosis.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void UnexplainedChange_IsReportedWithTheFirstChangedSignal()
    {
        Diagram before = Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");
        Diagram after = before.ReplaceElement(((BlockElement)before.Elements.First(e => e.Name == "G2")) with { Name = "G5" });

        StepDiagnosis diagnosis = StepDiagnoser.Diagnose(before, after);

        Assert.Equal(MistakeKind.Unknown, diagnosis.Kind);
        Assert.NotNull(diagnosis.FirstChanged);
    }
}
