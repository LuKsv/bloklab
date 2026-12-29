using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>The transfer function of a single loop as in the classes (ELE-022, tasks 2–5 of the set).</summary>
public sealed class CircuitLoopTransferTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => error.Message)));
        return task.Circuit;
    }

    private static string[] Formulas(Solution solution) => [.. solution.Steps.Where(step => step.Kind != StepKind.Check).SelectMany(step => step.Formulas).Select(TextFormatter.Format)];

    [Fact]
    public void Task5_GoesAsInTheNotes()
    {
        Solution solution = CircuitLoopTransfer.Explain(Parse("e 1 0\nC 1 2\nR 2 3\nL 3 0\nwyjście: uR"))!;

        Assert.Equal(
        [
            "e(t) = u_C + u_R + u_L",
            "i = u_R/R",
            "du_C/dt = i/C = u_R/(R*C)",
            "u_L = L*(di/dt) = L/R*(du_R/dt)",
            "de(t)/dt = du_C/dt + du_R/dt + du_L/dt = u_R/(R*C) + du_R/dt + L/R*(d^2u_R/dt^2)",
            "s*E(s) = 1/(R*C)*U_R(s) + s*U_R(s) + L/R*(s^2*U_R(s))",
            "U_R(s)*(L/R*s^2 + s + 1/(R*C)) = s*E(s)",
            "G(s) = U_R(s)/E(s) = s/(L/R*s^2 + s + 1/(R*C))",
        ], Formulas(solution));
        Assert.Equal("Prawo napięciowe Kirchhoffa", solution.Method);
        Assert.Equal("Wyniki obu metod są równe.", solution.Steps.Single(step => step.Kind == StepKind.Check).Verdict);
    }

    [Theory]
    [InlineData("e 1 0\nR 1 2\nC 2 0\nwyjście: uC", "G(s) = U_C(s)/E(s) = 1/(R*C*s + 1)")]
    [InlineData("e 1 0\nC 1 2\nR 2 0\nwyjście: uR", "G(s) = U_R(s)/E(s) = s/(s + 1/(R*C))")]
    [InlineData("e 1 0\nL 1 2\nR 2 0\nwyjście: uR", "G(s) = U_R(s)/E(s) = 1/(L/R*s + 1)")]
    public void Tasks2To4_GiveTheTransferInTheFormOfTheNotes(string script, string expected)
    {
        Solution solution = CircuitLoopTransfer.Explain(Parse(script))!;

        Assert.Equal(expected, TextFormatter.Format(solution.Result));
    }

    [Fact]
    public void Task3_DifferentiatesTheLaw_BecauseOfTheCapacitor()
    {
        Solution solution = CircuitLoopTransfer.Explain(Parse("e 1 0\nC 1 2\nR 2 0\nwyjście: uR"))!;

        Assert.Contains("de(t)/dt = du_C/dt + du_R/dt = u_R/(R*C) + du_R/dt", Formulas(solution));
        Assert.Contains("U_R(s)*(s + 1/(R*C)) = s*E(s)", Formulas(solution));
    }

    [Fact]
    public void APartDrawnTheOtherWay_IsTurnedAlongTheLoop_SoTheLawHasOnlyPluses()
    {
        Circuit drawn = Parse("e1 1 0\nR1 1 2\nL1 2 3\nC1 0 3\nwyjście: uC1");
        Assert.Null(CircuitLoopTransfer.Explain(drawn));

        Circuit along = CircuitLoopTransfer.AlongTheLoop(drawn);
        Solution solution = CircuitLoopTransfer.Explain(along)!;

        Assert.Equal("e_1(t) = u_R1 + u_L1 + u_C1", TextFormatter.Format(solution.Steps[0].Formulas[0]));
        Assert.Equal(CircuitTransfer.Compute(along), -CircuitTransfer.Compute(drawn));
        Assert.Same(along, CircuitLoopTransfer.AlongTheLoop(along));
    }

    [Theory]
    [InlineData("e 1 0\nR 1 2\nC 2 0\nwyjście: uR")]
    [InlineData("e 1 0\nR 1 2\nC 2 0\nwyjście: i(C)")]
    [InlineData("e 1 0\nR 1 2\nL 2 0\nwyjście: uL")]
    [InlineData("e 1 0\nL 1 2\nC 2 0\nwyjście: uC")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: uC")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: uL")]
    [InlineData("e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: i(L)")]
    [InlineData("e 1 0\nR1 1 2\nC1 2 3\nR2 3 0\nwyjście: uR2")]
    [InlineData("e 1 0\nC1 1 2\nL1 2 3\nC2 3 0\nwyjście: uC2")]
    [InlineData("e 1 0\nL 1 2\nR 2 0\nwyjście: i(R)")]
    public void TenLoops_GiveTheSameTransfer_AsTheImpedances(string script)
    {
        Circuit circuit = Parse(script);

        Solution solution = CircuitLoopTransfer.Explain(circuit)!;

        Assert.NotNull(solution);
        Assert.Equal("Wyniki obu metod są równe.", solution.Steps.Single(step => step.Kind == StepKind.Check).Verdict);
        Assert.DoesNotContain(Formulas(solution), formula => formula.Contains(" - ", StringComparison.Ordinal));
    }

    [Fact]
    public void ACircuitWithTwoLoops_HasNoLoopFlow()
    {
        Assert.Null(CircuitLoopTransfer.Explain(Parse("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2")));
    }
}
