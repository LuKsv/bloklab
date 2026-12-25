using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;

namespace BlokLab.Editing.Tests.Circuits;

public sealed class CircuitLayoutTests
{
    public const string Task2 = "e 1 0\nR 1 2\nC 2 0\nwyjście: uC";
    public const string Task3 = "e 1 0\nC 1 2\nR 2 0\nwyjście: uR";
    public const string Task4 = "e 1 0\nL 1 2\nR 2 0\nwyjście: uR";
    public const string Task5 = "e 1 0\nC 1 2\nR 2 3\nL 3 0\nwyjście: uR";

    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.Circuit;
    }

    private static PlacedPart Part(CircuitLayout layout, string name) => layout.Parts.Single(part => part.Part.Name == name);

    [Theory]
    [InlineData(Task2)]
    [InlineData(Task3)]
    [InlineData(Task4)]
    [InlineData(Task5)]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 2\nC 2 0\nwyjście: uC")]
    [InlineData("e 1 0\nR1 1 2\nR2 2 3\nR3 1 3\nR4 3 0\nC 2 0\nwyjście: i(R4)")]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: uC1")]
    public void TheDrawing_HasNoWireOnAWire_AndNoWireThroughAPart(string script)
    {
        Circuit circuit = Parse(script);

        CircuitLayout layout = CircuitLayout.Of(circuit);

        Assert.Empty(layout.Problems());
        Assert.Equal(circuit.Parts.Length, layout.Parts.Length);
        Assert.All(layout.Wires, wire => Assert.True(wire.From.X == wire.To.X || wire.From.Y == wire.To.Y));
        Assert.All(layout.Parts, part => Assert.InRange(part.Center.X, 0, layout.Width));
    }

    [Fact]
    public void Task5_LooksLikeTheSheet()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse(Task5));

        PlacedPart e = Part(layout, "e");
        PlacedPart c = Part(layout, "C");
        PlacedPart r = Part(layout, "R");
        PlacedPart l = Part(layout, "L");
        Assert.Equal(PartOrientation.Vertical, e.Orientation);
        Assert.True(e.PlusFirst);
        Assert.Equal(PartOrientation.Horizontal, c.Orientation);
        Assert.Equal(PartOrientation.Horizontal, r.Orientation);
        Assert.Equal(PartOrientation.Vertical, l.Orientation);
        Assert.True(e.Center.X < c.Center.X && c.Center.X < r.Center.X && r.Center.X < l.Center.X);
        Assert.Equal(c.Center.Y, r.Center.Y);
        Assert.NotNull(layout.GroundAt);
        Assert.Equal("u_R(t)", layout.Output?.Label);
        Assert.False(layout.Output!.Current);
    }

    [Fact]
    public void TheVoltageArrow_PointsToThePlusTerminal()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse(Task2));

        PlacedPart c = Part(layout, "C");
        Assert.True(c.PlusFirst);
        Assert.True(layout.Output!.To.Y < layout.Output.From.Y);
        Assert.Equal("u_C(t)", layout.Output.Label);
    }

    [Fact]
    public void AParallelPart_GoesToALaneAbove_AndTheNodesHaveDots()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse("e 1 0\nR1 1 2\nR2 1 2\nC 2 0\nwyjście: uC"));

        Assert.True(Part(layout, "R2").Center.Y < Part(layout, "R1").Center.Y);
        Assert.NotEmpty(layout.Junctions);
    }

    [Fact]
    public void TheCaption_ShowsANumericValue()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse("e 1 0\nR 1 2 2\nC 2 0 1/2\nwyjście: uC"));

        Assert.Equal("R = 2", Part(layout, "R").Label);
        Assert.Equal("C = 1/2", Part(layout, "C").Label);
        Assert.Equal("e(t)", Part(layout, "e").Label);
    }

    [Fact]
    public void AnIncompleteCircuit_IsStillDrawn()
    {
        CircuitLayout layout = CircuitLayout.Of(Circuit.Empty.Add(new ResistorPart("R", 1, 2)));

        Assert.Single(layout.Parts);
        Assert.Null(layout.Output);
        Assert.Empty(layout.Problems());
    }
}
