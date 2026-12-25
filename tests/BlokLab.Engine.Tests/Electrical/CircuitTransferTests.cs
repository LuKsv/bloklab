using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class CircuitTransferTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.Circuit;
    }

    private static RationalFunction Value(string text) => BlockValues.Parse(text);

    [Theory]
    [InlineData(CircuitScriptTests.Task2, "1/(R*C*s + 1)", "1/(RCs + 1)")]
    [InlineData(CircuitScriptTests.Task3, "R*C*s/(R*C*s + 1)", "RCs/(RCs + 1)")]
    [InlineData(CircuitScriptTests.Task4, "R/(L*s + R)", "R/(Ls + R)")]
    [InlineData(CircuitScriptTests.Task5, "R*C*s/(L*C*s^2 + R*C*s + 1)", "RCs/(LCs² + RCs + 1)")]
    public void TheTasks_HaveTheTransferOfTheDocument(string script, string expected, string shown)
    {
        Circuit circuit = Parse(script);

        Assert.Equal(Value(expected), CircuitTransfer.Compute(circuit));
        Assert.Equal(Value(expected), CircuitTransfer.ByDivider(circuit));
        Solution solution = CircuitTransfer.Explain(circuit);
        Assert.Equal("Dzielnik napięcia", solution.Method);
        Assert.Contains("metoda potencjałów węzłowych", solution.VerifiedBy);
        Assert.Empty(solution.Warnings);
        Assert.Equal("G(s) = " + shown, UnicodeFormatter.Format(solution.Result).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("=", " = ", StringComparison.Ordinal).Replace("+", " + ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2", "1/(R1*C1*R2*C2*s^2 + (R1*C1 + R2*C2 + R1*C2)*s + 1)")]
    [InlineData("e 1 0\nR1 1 2\nL1 2 0\nR2 2 3\nC1 3 0\nwyjście: uC1", null)]
    [InlineData("e 1 0\nL1 1 2\nC1 2 0\nL2 2 3\nR1 3 0\nwyjście: uR1", null)]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nR3 3 4\nC3 4 0\nwyjście: uC3", null)]
    [InlineData("j 1 0\nR1 1 0\nL1 1 2\nC1 2 0\nwyjście: uC1", "R1/(L1*C1*s^2 + R1*C1*s + 1)")]
    [InlineData("e 1 0\nR1 1 2\nC1 2 0\nR2 2 0\nwyjście: i(R2)", "1/(R1*R2*C1*s + R1 + R2)")]
    [InlineData("e 1 0\nR1 2 1\nC1 0 2\nwyjście: uC1", "-1/(R1*C1*s + 1)")]
    [InlineData("e 1 0\nR1 1 2 2\nC1 2 0 1/2\nR2 2 3 1\nL1 3 0 3\nwyjście: uL1", null)]
    public void TheLadders_HaveTheSameTransferByBothMethods(string script, string? expected)
    {
        Circuit circuit = Parse(script);

        RationalFunction nodal = CircuitTransfer.Compute(circuit);
        Assert.Equal(nodal, CircuitTransfer.ByDivider(circuit));
        if (expected is not null)
        {
            Assert.Equal(Value(expected), nodal);
        }

        Solution solution = CircuitTransfer.Explain(circuit);
        Assert.Empty(solution.Warnings);
        Assert.Single(solution.VerifiedBy);
        Assert.Contains(solution.Steps, step => step.Kind == StepKind.Check && step.Verdict == "Wyniki obu metod są równe.");
    }

    [Fact]
    public void ALadder_NamesItsParallelConnection()
    {
        Solution solution = CircuitTransfer.Explain(Parse("e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: uC2"));

        SolutionStep equivalent = Assert.Single(solution.Steps, step => step.RuleId == "circuit.transfer.equivalent");
        Assert.Contains("Z_z1", UnicodeFormatter.Format(equivalent.Formulas[0]).Replace("z₁", "_z1", StringComparison.Ordinal), StringComparison.Ordinal);
        SolutionStep divider = Assert.Single(solution.Steps, step => step.RuleId == "circuit.transfer.divider");
        Assert.Equal(2, divider.Formulas.Length);
        Assert.IsType<CircuitSnapshot>(solution.Steps[0].Snapshot);
        Assert.True(((CircuitSnapshot)solution.Steps[0].Snapshot!).Operator);
    }

    [Fact]
    public void ABridge_IsSolvedByTheNodes_AndCheckedByTheFullSystem()
    {
        Circuit bridge = Parse("e 1 0\nR1 1 2\nR2 1 3\nC1 2 0\nC2 3 0\nR3 2 3\nwyjście: u(2,3)");

        Assert.Null(CircuitTransfer.ByDivider(bridge));
        Solution solution = CircuitTransfer.Explain(bridge);
        Assert.Equal("Metoda potencjałów węzłowych", solution.Method);
        Assert.Contains("pełna metoda węzłowa z prądami źródeł napięcia", solution.VerifiedBy);
        Assert.Contains(solution.Steps, step => step.RuleId == "circuit.transfer.cramer");
        Assert.Empty(solution.Warnings);
    }

    [Fact]
    public void ABalancedBridge_HasNoOutput()
    {
        Circuit bridge = Parse("e 1 0\nR1 1 2 1\nR2 1 3 1\nR4 2 0 1\nR5 3 0 1\nR3 2 3 1\nwyjście: u(2,3)");

        Assert.Equal(RationalFunction.Zero, CircuitTransfer.Compute(bridge));
    }

    [Fact]
    public void AFloatingSource_GetsItsCurrentAsAnUnknown()
    {
        Circuit circuit = Parse("e 1 2\nR1 2 0\nR2 1 0\nwyjście: uR1");

        CircuitNodalSystem system = CircuitNodalSystem.Build(circuit);
        Assert.Single(system.UnknownCurrents);
        Assert.Equal(Value("-R1/(R1 + R2)"), CircuitTransfer.Compute(circuit));
        Assert.Equal(CircuitTransfer.Compute(circuit), CircuitTransfer.ByDivider(circuit));
    }

    [Fact]
    public void AnotherSource_IsAShortCircuit()
    {
        Circuit circuit = Parse("e1 1 0\nR1 1 2\nR2 2 3\ne2 3 0\nwejście: e1\nwyjście: uR2");

        Assert.Equal(Value("R2/(R1 + R2)"), CircuitTransfer.Compute(circuit));
        Assert.Equal(CircuitTransfer.Compute(circuit), CircuitTransfer.ByDivider(circuit));
    }

    [Fact]
    public void TheCurrentOfTheSource_IsTheInverseOfTheImpedance()
    {
        Circuit circuit = Parse("e 1 0\nR 1 2\nL 2 0\nwyjście: i(e)");

        Assert.Equal(Value("1/(L*s + R)"), CircuitTransfer.Compute(circuit));
    }

    [Fact]
    public void TheDisplay_HasAPositiveLeadingCoefficient()
    {
        Assert.Equal("−1/(RCs + 1)", UnicodeFormatter.Format(CircuitTransfer.Display(Value("-1/(R*C*s + 1)"))));
        Assert.Equal("U_C", CircuitTransfer.OutputName(CircuitOutput.VoltageOf("C")));
        Assert.Equal("U_23", CircuitTransfer.OutputName(CircuitOutput.Between(2, 3)));
    }

    [Fact]
    public void AWrongCircuit_IsRejectedInPolish()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => CircuitTransfer.Compute(Circuit.Empty));

        Assert.Contains("Obwód jest pusty", error.Message, StringComparison.Ordinal);
    }
}
