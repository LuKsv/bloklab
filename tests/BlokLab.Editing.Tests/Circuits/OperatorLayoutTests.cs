using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;

namespace BlokLab.Editing.Tests.Circuits;

public sealed class OperatorLayoutTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => error.Message)));
        return task.Circuit;
    }

    [Fact]
    public void TheOperatorCircuit_ShowsImpedancesAndTransforms()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse(CircuitLayoutTests.Task5), operatorForm: true);

        Assert.Equal(["E(s)", "1/(Cs)", "R", "Ls"], layout.Parts.Select(part => part.Label));
        Assert.Equal("U_R(s)", layout.Output!.Label);
        Assert.Empty(layout.Problems());
    }

    [Fact]
    public void ThePlainCircuit_KeepsTheNames()
    {
        CircuitLayout plain = CircuitLayout.Of(Parse(CircuitLayoutTests.Task5), operatorForm: false);

        Assert.Equal(["e(t)", "C", "R", "L"], plain.Parts.Select(part => part.Label));
        Assert.Equal("u_R(t)", plain.Output!.Label);
    }

    [Fact]
    public void NumericValues_GiveNumericImpedances()
    {
        CircuitLayout layout = CircuitLayout.Of(Parse("j 1 0\nR 1 0 2\nL 1 2 3\nC 2 0 1/2\nwyjście: i(C)"), operatorForm: true);

        Assert.Equal(["J(s)", "2", "3s", "2/s"], layout.Parts.Select(part => part.Label));
        Assert.Equal("I_C(s)", layout.Output!.Label);
    }
}
