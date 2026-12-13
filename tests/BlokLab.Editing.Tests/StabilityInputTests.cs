using BlokLab.Algebra;
using BlokLab.Editing;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Tasks;

namespace BlokLab.Editing.Tests;

public class StabilityInputTests
{
    private static TransferSolutions Solve(string script) =>
        Assert.Single(TransferSolutions.SolveAll(BlokScriptParser.Parse(script)));

    private const string PController = "wejścia: U\nwyjścia: Y\nU -> S1 -> K_p -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = 1/(s*(s+2))\n";

    [Fact]
    public void AParameterWithoutAValue_StaysASymbol_AndGivesTheCondition()
    {
        // Y/U = K_p/(s^2 + 2s + K_p): stable for K_p > 0.
        TransferSolutions transfer = Solve(PController);

        string input = transfer.StabilityInput!;

        CharacteristicPolynomial polynomial = CharacteristicPolynomial.Parse(input).Polynomial!;
        Assert.Equal(2, polynomial.Degree);
        Assert.Single(polynomial.Parameters);
        TaskResult result = new StabilityTaskType().Solve(input);
        Assert.True(result.Succeeded);
        Assert.Contains("K_p > 0", string.Join("\n", result.Solutions.Select(solution => BlokLab.Algebra.Display.TextFormatter.Format(solution.Result))), StringComparison.Ordinal);
    }

    [Fact]
    public void WithAllValues_TheInputIsTheNumericDenominator()
    {
        TransferSolutions transfer = Solve(PController + "K_p = 4\n");

        Assert.Equal(CharacteristicPolynomial.Parse("s^2 + 2*s + 4").Polynomial!.Polynomial, CharacteristicPolynomial.Parse(transfer.StabilityInput!).Polynomial!.Polynomial);
    }

    [Fact]
    public void WithoutValues_ThereIsNoSInTheDenominator_SoNothingToStudy()
    {
        TransferSolutions transfer = Solve("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n");

        Assert.Null(transfer.StabilityInput);
    }
}
