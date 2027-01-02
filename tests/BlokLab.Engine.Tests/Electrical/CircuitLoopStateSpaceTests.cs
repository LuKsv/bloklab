using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>
/// The state equations of a single loop as in task 5 of the classes (ELE-024): x₁ = u_C, x₂ = i_L, ẋ₁ = du_C/dt = i/C = (1/C)x₂,
/// the voltage law, ẋ₂ = −(1/L)x₁ − (R/L)x₂ + e(t)/L, „równanie stanu” and „równanie wyjścia”; the model has the transfer function.
/// </summary>
public sealed class CircuitLoopStateSpaceTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.Circuit;
    }

    private static string[] Formulas(Solution solution, string rule) => [.. solution.Steps.Single(step => step.RuleId == rule).Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task5_FollowsTheClasses()
    {
        Solution solution = CircuitStateSpace.Explain(Parse(CircuitScriptTests.Task5));

        Assert.Equal(["circuit.state.loop.variables", "circuit.state.loop.kvl", "circuit.state.loop.rates", "circuit.state.loop.state", "circuit.state.loop.output", "circuit.state.check"], solution.Steps.Select(step => step.RuleId));
        Assert.Equal(["x₁ = u_C", "x₂ = i_L"], Formulas(solution, "circuit.state.loop.variables"));
        Assert.Contains("i_L = i", solution.Steps[0].Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Equal(["e(t) = u_C + Ri + L(di/dt)"], Formulas(solution, "circuit.state.loop.kvl"));
        Assert.Equal(["ẋ₁ = du_C/dt = i/C = (1/C)x₂", "ẋ₂ = di/dt = −(1/L)x₁ − (R/L)x₂ + e(t)/L"], Formulas(solution, "circuit.state.loop.rates"));
        Assert.Equal("Równanie stanu", solution.Steps[3].Title);
        Assert.Equal("Równanie wyjścia", solution.Steps[4].Title);
        Assert.Equal(["A = ⎡0     1/C⎤\n⎣−1/L  −R/L⎦", "B = ⎡0⎤\n⎣1/L⎦"], Formulas(solution, "circuit.state.loop.state")[1..]);
        Assert.Equal(["C = ⎡0  R⎤", "D = ⎡0⎤"], Formulas(solution, "circuit.state.loop.output")[1..]);
        Assert.Equal("Transmitancja z równań stanu jest równa transmitancji obwodu.", solution.Steps[^1].Verdict);
        Assert.Empty(solution.Warnings);
    }

    [Fact]
    public void ALoopWithoutAnInductor_TakesTheCurrentFromTheVoltageLaw()
    {
        Solution solution = CircuitStateSpace.Explain(Parse(CircuitScriptTests.Task2));

        Assert.Equal(["i = (e(t) − x₁)/R", "ẋ₁ = du_C/dt = i/C = −(1/(RC))x₁ + e(t)/(RC)"], Formulas(solution, "circuit.state.loop.rates"));
        Assert.DoesNotContain("cewki", solution.Steps[0].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CircuitScriptTests.Task2)]
    [InlineData(CircuitScriptTests.Task3)]
    [InlineData(CircuitScriptTests.Task4)]
    [InlineData(CircuitScriptTests.Task5)]
    [InlineData("e 1 0\nR 1 2\nL 2 0\nwyjście: uL")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: uC")]
    [InlineData("e 1 0\nC1 1 2\nR 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nR1 1 2\nL 2 3\nR2 3 4\nC 4 0\nwyjście: i(e)")]
    public void EverySingleLoop_FollowsTheClasses_AndHasTheTransferOfTheCircuit(string script)
    {
        Circuit circuit = Parse(script);

        Solution solution = CircuitStateSpace.Explain(circuit);

        Assert.Equal("circuit.state.loop.variables", solution.Steps[0].RuleId);
        Assert.Equal(CircuitTransfer.Compute(circuit), CircuitStateSpace.Of(circuit).Model.Transfer()[0, 0]);
        Assert.Equal("Transmitancja z równań stanu jest równa transmitancji obwodu.", solution.Steps[^1].Verdict);
    }

    [Fact]
    public void ACircuitWithTwoLoops_KeepsTheGeneralWay()
    {
        Solution solution = CircuitStateSpace.Explain(Parse("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2"));

        Assert.Equal("circuit.state.variables", solution.Steps[0].RuleId);
        Assert.Empty(solution.Warnings);
    }
}
