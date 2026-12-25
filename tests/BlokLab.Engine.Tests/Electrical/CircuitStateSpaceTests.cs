using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class CircuitStateSpaceTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.Circuit;
    }

    private static RationalFunction V(string text) => BlockValues.Parse(text);

    [Fact]
    public void Task5_HasTheMatricesOfTheDocument()
    {
        CircuitStateSpace space = CircuitStateSpace.Of(Parse(CircuitScriptTests.Task5));

        Assert.Equal(["C", "L"], space.States.Select(part => part.Name));
        Assert.Equal(new RationalMatrix([[RationalFunction.Zero, V("1/C")], [V("-1/L"), V("-R/L")]]), space.Model.A);
        Assert.Equal(new RationalMatrix([[RationalFunction.Zero], [V("1/L")]]), space.Model.B);
        Assert.Equal(new RationalMatrix([[RationalFunction.Zero, V("R")]]), space.Model.C);
        Assert.Equal(new RationalMatrix([[RationalFunction.Zero]]), space.Model.D);
    }

    [Fact]
    public void Task5_IsExplained_AndChecked()
    {
        Solution solution = CircuitStateSpace.Explain(Parse(CircuitScriptTests.Task5));

        Assert.Empty(solution.Warnings);
        Assert.Equal(5, solution.Steps.Length);
        Assert.Equal("Transmitancja z równań stanu jest równa transmitancji obwodu.", solution.Steps[^1].Verdict);
    }

    [Theory]
    [InlineData(CircuitScriptTests.Task2)]
    [InlineData(CircuitScriptTests.Task3)]
    [InlineData(CircuitScriptTests.Task4)]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nR1 1 2\nL1 2 0\nR2 2 3\nC1 3 0\nwyjście: i(C1)")]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: uL1")]
    [InlineData("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: i(e)")]
    public void TheModel_HasTheTransferOfTheCircuit(string script)
    {
        Circuit circuit = Parse(script);

        CircuitStateSpace space = CircuitStateSpace.Of(circuit);

        Assert.Equal(CircuitTransfer.Compute(circuit), space.Model.Transfer()[0, 0]);
        Assert.Empty(CircuitStateSpace.Explain(circuit).Warnings);
    }

    [Fact]
    public void ALoopOfCapacitors_HasDependentStates()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => CircuitStateSpace.Of(Parse("e 1 0\nR 1 2\nC1 2 0\nC2 2 0\nwyjście: uC1")));

        Assert.Contains("pętlę złożoną z samych kondensatorów", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACutOfInductors_HasDependentStates()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => CircuitStateSpace.Of(Parse("e 1 0\nR1 1 2\nL1 2 3\nL2 3 0\nR2 2 0\nwyjście: uR2")));

        Assert.Contains("same cewki", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AResistiveCircuit_HasNoStates()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => CircuitStateSpace.Of(Parse("e 1 0\nR1 1 2\nR2 2 0\nwyjście: uR2")));

        Assert.Contains("nie ma zmiennych stanu", error.Message, StringComparison.Ordinal);
    }
}
