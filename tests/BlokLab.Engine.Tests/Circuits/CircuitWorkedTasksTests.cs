using BlokLab.Algebra.Display;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Circuits;

/// <summary>Eight circuits with U_wy/U_we computed by hand on paper (Z₂/(Z₁ + Z₂)); both the impedance and the node-potential method must give it.</summary>
public class CircuitWorkedTasksTests
{
    public static TheoryData<string, string, string> Circuits => new()
    {
        // Z1 = 2, Z2 = 2/s: (2/s)/(2 + 2/s) = 1/(s + 1).
        { "RC low-pass", "szeregowo: R1\npoprzecznie: C1\nR1 = 2\nC1 = 1/2", "1/(s+1)" },
        // Z1 = 2, Z2 = s: s/(s + 2).
        { "RL divider", "szeregowo: R1\npoprzecznie: L1\nR1 = 2\nL1 = 1", "s/(s+2)" },
        // Z1 = 1/s, Z2 = 1: 1/(1 + 1/s) = s/(s + 1).
        { "CR high-pass", "szeregowo: C1\npoprzecznie: R1\nR1 = 1\nC1 = 1", "s/(s+1)" },
        // Z1 = 2 + s, Z2 = 1/s: 1/(s² + 2s + 1).
        { "series RLC across C", "szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1", "1/(s^2+2*s+1)" },
        // Z1 = s + 1/s, Z2 = 1: s/(s² + s + 1).
        { "series RLC across R", "szeregowo: L1 + C1\npoprzecznie: R1\nR1 = 1\nL1 = 1\nC1 = 1", "s/(s^2+s+1)" },
        // Z1 = 1 + s/(s² + 1), Z2 = 1: (s² + 1)/(2s² + s + 2).
        { "R in series with L parallel C", "szeregowo: R1 + (L1 || C1)\npoprzecznie: R2\nR1 = 1\nR2 = 1\nL1 = 1\nC1 = 1", "(s^2+1)/(2*s^2+s+2)" },
        // Y2 = s + s/(s + 1) = (s² + 2s)/(s + 1), Z2 = (s + 1)/(s² + 2s), Z1 = 1: (s + 1)/(s² + 3s + 1).
        { "RC ladder", "szeregowo: R1\npoprzecznie: C1 || (R2 + C2)\nR1 = 1\nR2 = 1\nC1 = 1\nC2 = 1", "(s+1)/(s^2+3*s+1)" },
        // Z1 = 1/s, Z2 = s/(s + 1): s²/(s² + s + 1).
        { "second-order high-pass", "szeregowo: C1\npoprzecznie: R1 || L1\nR1 = 1\nL1 = 1\nC1 = 1", "s^2/(s^2+s+1)" },
    };

    [Theory]
    [MemberData(nameof(Circuits))]
    public void WorkedCircuit_BothMethodsGiveTheHandResult(string name, string text, string expected)
    {
        TaskResult result = new CircuitTaskType().Solve(text);

        Assert.True(result.Succeeded, name + ": " + string.Join(" ", result.Errors));
        Assert.Equal(2, result.Solutions.Length);
        string hand = TextFormatter.Format(DisplayBuilder.FromRational(BlockValues.Parse(expected)));
        Assert.All(result.Solutions, solution =>
        {
            Assert.True(solution.Warnings.IsEmpty, name);
            Assert.NotEmpty(solution.VerifiedBy);
            Assert.Contains(hand, TextFormatter.Format(solution.Result), StringComparison.Ordinal);
        });
    }
}
