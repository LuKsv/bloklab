using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.StateSpace;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.StateSpace;

public class StateSpaceTaskTypeTests
{
    private static readonly StateSpaceTaskType Type = new();

    private static string ResultText(TaskResult result) =>
        string.Join("\n", result.Solutions.Select(solution => TextFormatter.Format(solution.Result)));

    [Fact]
    public void SemicolonMatrices_GiveTheHandTransfer()
    {
        TaskResult result = Type.Solve("A = [0 1; -2 -3]\nB = [0; 1]\nC = [1 0]\nD = [0]");

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.Contains("G (s) = 1/(s^2 + 3*s + 2)", ResultText(result), StringComparison.Ordinal);
    }

    [Fact]
    public void NestedBrackets_AndMissingD_AreAccepted()
    {
        StateSpaceModel? nested = StateSpaceInput.ParseModel("A = [[-1]]\nB = [[2]]\nC = [[3]]", out string? error);

        Assert.Null(error);
        Assert.Equal(BlockValues.Parse("6/(s+1)"), nested!.Transfer()[0, 0]);
    }

    [Fact]
    public void AParameterStaysExact()
    {
        StateSpaceModel model = StateSpaceInput.ParseModel("A = [0 1; -K -2]\nB = [0; 1]\nC = [1, 0]", out _)!;

        Assert.Equal(BlockValues.Parse("1/(s^2+2*s+K)"), model.Transfer()[0, 0]);
    }

    [Fact]
    public void ATransferFunction_GivesBothCanonicalForms()
    {
        TaskResult result = Type.Solve("1/(s^2+3*s+2)");

        Assert.True(result.Succeeded, string.Join(" ", result.Errors));
        Assert.Equal(2, result.Solutions.Length);
    }

    [Theory]
    [InlineData("", "Wpisz macierze")]
    [InlineData("A = [1 2]\nB = [1]\nC = [1]", "kwadratowa")]
    [InlineData("A = [1]\nB = [1]", "Brakuje macierzy C")]
    [InlineData("A = [1]\nA = [2]\nB = [1]\nC = [1]", "dwa razy")]
    [InlineData("A = [1 2; 3]\nB = [1; 1]\nC = [1 1]", "różną liczbę")]
    [InlineData("A = [s]\nB = [1]\nC = [1]", "zmienną s")]
    [InlineData("A = [1 +]\nB = [1]\nC = [1]", "nie rozumiem elementu")]
    [InlineData("A = [1]\nB = [1]\nC = [1]\nD = [1 1]", "rozmiar 1×1")]
    [InlineData("A = [1]\nB = [1]\nC = [1]\nx", "Nie rozumiem wiersza")]
    [InlineData("A = []\nB = [1]\nC = [1]", "pusta")]
    public void BadInput_GivesAPolishMessage_NeverThrows(string input, string fragment)
    {
        TaskResult result = Type.Solve(input);

        Assert.False(result.Succeeded);
        Assert.Contains(fragment, string.Join(" ", result.Errors), StringComparison.Ordinal);
        Assert.DoesNotContain("exception", string.Join(" ", result.Errors), StringComparison.OrdinalIgnoreCase);
    }
}
