using BlokLab.Algebra.Display;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Circuits;

/// <summary>Circuits typed as text; every transfer U_wy/U_we is computed by hand.</summary>
public class CircuitTaskTypeTests
{
    private static readonly CircuitTaskType Type = new();

    // Text, hand transfer.
    [Theory]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR1 = 2\nC1 = 1/2", "1/(s+1)")]                       // 1/(RCs + 1)
    [InlineData("szeregowo: R1\npoprzecznie: L1\nR1 = 2\nL1 = 1", "s/(s+2)")]                         // sL/(R + sL)
    [InlineData("szeregowo: C1\npoprzecznie: R1\nR1 = 1\nC1 = 1", "s/(s+1)")]                         // CR high-pass
    [InlineData("szeregowo: R1 + L1\npoprzecznie: C1\nR1 = 2\nL1 = 1\nC1 = 1", "1/(s^2+2*s+1)")]       // 1/(LCs² + RCs + 1)
    [InlineData("szeregowo: L1 + C1\npoprzecznie: R1\nR1 = 1\nL1 = 1\nC1 = 1", "s/(s^2+s+1)")]         // across R
    [InlineData("szeregowo: R1\npoprzecznie: R2 || C1\nR1 = 1\nR2 = 1\nC1 = 1", "1/(s+2)")]            // Z2 = 1/(1 + s)
    [InlineData("SZEREGOWO: R1\nPOPRZECZNIE: R2\nR1 = 1\nR2 = 3", "3/4")]                              // resistive
    [InlineData("szeregowo: R1\npoprzecznie: C1", "1/(R1*C1*s+1)")]                                   // symbols stay
    [InlineData("szeregowo: R1 + (L1 || C1)\npoprzecznie: R2\nR1 = 1\nR2 = 1\nL1 = 1\nC1 = 1", "(s^2+1)/(2*s^2+s+2)")]
    public void WorkedCircuit_GivesTheHandTransfer(string text, string expected)
    {
        TaskResult result = Type.Solve(text);

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.Contains(TextFormatter.Format(DisplayBuilder.FromRational(BlockValues.Parse(expected))), TextFormatter.Format(result.Solutions[0].Result), StringComparison.Ordinal);
        Assert.Contains("metoda admitancji: Y₁/(Y₁ + Y₂), gdzie Y = 1/Z", result.Solutions[0].VerifiedBy);
    }

    [Fact]
    public void ParallelBindsStrongerThanSeries()
    {
        DividerCircuit circuit = CircuitParser.Parse("szeregowo: R1 + L1 || C1\npoprzecznie: R2", out string? error)!;

        Assert.Null(error);
        Assert.Equal("R1 + (L1 ‖ C1)", circuit.Series.Describe());
    }

    [Fact]
    public void TheExample_Solves() => Assert.True(Type.Solve(Type.Example).Succeeded);

    [Theory]
    [InlineData("", "Wpisz oba ramiona")]
    [InlineData("szeregowo: R1", "Brakuje ramienia „poprzecznie”")]
    [InlineData("poprzecznie: C1", "Brakuje ramienia „szeregowo”")]
    [InlineData("szeregowo: R1\nszeregowo: R2\npoprzecznie: C1", "dwa razy")]
    [InlineData("szeregowo: R1 +\npoprzecznie: C1", "brakuje nazwy")]
    [InlineData("szeregowo: (R1\npoprzecznie: C1", "nawiasu")]
    [InlineData("szeregowo: X1\npoprzecznie: C1", "musi zaczynać się od R")]
    [InlineData("szeregowo: R1 # 2\npoprzecznie: C1", "Nie rozumiem znaku")]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR1 = K", "bez liter")]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR1 = 0", "wartość zero")]
    [InlineData("szeregowo: R1\npoprzecznie: C1\nR9 = 3", "takiego elementu nie ma")]
    [InlineData("szeregowo: R1\npoprzecznie: R1", "mają nazwę „R1”")]
    [InlineData("coś innego", "Nie rozumiem wiersza")]
    public void BadInput_GivesAPolishMessage_NeverThrows(string text, string fragment)
    {
        TaskResult result = Type.Solve(text);

        Assert.False(result.Succeeded);
        Assert.Contains(fragment, string.Join(" ", result.Errors), StringComparison.Ordinal);
    }
}
