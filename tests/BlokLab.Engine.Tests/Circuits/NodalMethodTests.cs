using BlokLab.Algebra;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Circuits;

/// <summary>The method of node potentials: hand results for ladders, and agreement with the impedance method.</summary>
public class NodalMethodTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static DividerCircuit Parse(string text) => CircuitParser.Parse(text, out string? error) ?? throw new InvalidOperationException(error);

    // Text, hand transfer, number of unknown nodes.
    [Theory]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR1 = 2\nC1 = 1/2", "1/(s+1)", 1)]
    [InlineData("szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1", "1/(s^2+2*s+1)", 2)]
    [InlineData("szeregowo: L1 + C1\npoprzecznie: R1\nR1 = 1\nL1 = 1\nC1 = 1", "s/(s^2+s+1)", 2)]
    [InlineData("szeregowo: R1\npoprzecznie: R2 || C1\nR1 = 1\nR2 = 1\nC1 = 1", "1/(s+2)", 1)]
    [InlineData("szeregowo: R1\npoprzecznie: R2\nR1 = 1\nR2 = 3", "3/4", 1)]
    // Z1 = 1 + s/(s² + 1), Z2 = 1: 1/(1 + Z1).
    [InlineData("szeregowo: R1 + (L1 || C1)\npoprzecznie: R2\nR1 = 1\nR2 = 1\nL1 = 1\nC1 = 1", "(s^2+1)/(2*s^2+s+2)", 2)]
    // Z1 = 1 + s + 1 = s + 2, Z2 = 1/s: (1/s)/(s + 2 + 1/s) = 1/(s² + 2s + 1).
    [InlineData("szeregowo: R1 + L1 + R2\npoprzecznie: C1\nR1 = 1\nR2 = 1\nL1 = 1\nC1 = 1", "1/(s^2+2*s+1)", 3)]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR1 = 1\nC1 = 1", "1/(s+1)", 1)]
    public void WorkedCircuit_GivesTheHandTransfer(string text, string expected, int unknowns)
    {
        DividerCircuit circuit = Parse(text);

        var solution = NodalExplainer.Explain(circuit);

        Assert.Equal(unknowns, CircuitNetlist.From(circuit).Unknowns.Length);
        Assert.True(solution.Warnings.IsEmpty);
        Assert.Contains("metoda impedancji: Z₂/(Z₁ + Z₂)", solution.VerifiedBy);
        Assert.Equal(["Węzły i admitancje", "Prawo prądowe Kirchhoffa w węzłach", "Układ równań Y·U = b·U_we", "Wzór Cramera"], solution.Steps.Select(step => step.Title));
        Assert.Contains(BlokLab.Algebra.Display.TextFormatter.Format(BlokLab.Algebra.Display.DisplayBuilder.FromRational(R(expected))), BlokLab.Algebra.Display.TextFormatter.Format(solution.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void ANetlist_NumbersTheNodesAndBranches()
    {
        CircuitNetlist netlist = CircuitNetlist.From(Parse("szeregowo: R1 + L1\npoprzecznie: R2 || C1"));

        Assert.Equal(4, netlist.NodeCount);
        Assert.Equal(["R1", "L1", "R2", "C1"], netlist.Branches.Select(branch => branch.Name));
        Assert.Equal([(1, 3), (3, 2), (2, 0), (2, 0)], netlist.Branches.Select(branch => (branch.NodeA, branch.NodeB)));
        Assert.Equal([2, 3], netlist.Unknowns);
    }

    [Fact]
    public void SymbolicLadder_AgreesWithTheImpedanceMethod()
    {
        DividerCircuit circuit = Parse("szeregowo: R1 + L1\npoprzecznie: R2 || C1");

        var solution = NodalExplainer.Explain(circuit);

        Assert.True(solution.Warnings.IsEmpty);
        Assert.Contains("metoda impedancji: Z₂/(Z₁ + Z₂)", solution.VerifiedBy);
    }

    [Fact]
    public void TheTaskType_GivesBothMethods()
    {
        var result = new BlokLab.Engine.Tasks.CircuitTaskType().Solve("szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1");

        Assert.Equal(["Impedancje operatorowe", "Metoda potencjałów węzłowych"], result.Solutions.Select(solution => solution.Method));
    }

    [Fact]
    public void TooManyNodes_AreRejectedInPolish()
    {
        DividerCircuit circuit = Parse("szeregowo: R1 + L1 + R2 + L2 + R3 + L3 + R4 + L4\npoprzecznie: C1");

        Assert.Contains("najwyżej", Assert.Throws<ArgumentException>(() => NodalExplainer.Explain(circuit)).Message, StringComparison.Ordinal);
    }
}
