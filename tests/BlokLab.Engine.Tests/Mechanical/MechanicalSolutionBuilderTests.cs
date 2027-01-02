using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The whole solution of a mechanical task (MEC-008): the theory, „Dane”, the parts in the order of the classes, „Wynik”, and the
/// Polish mistakes of the task type.
/// </summary>
public sealed class MechanicalSolutionBuilderTests
{
    private static readonly MechanicalTaskType Type = new();

    private static Solution Solve(string text)
    {
        TaskResult result = Type.Solve(text);
        Assert.True(result.Succeeded, string.Join("\n", result.Errors));
        return Assert.Single(result.Solutions);
    }

    [Fact]
    public void TheExample_HasEveryPart()
    {
        Solution solution = Solve(Type.Example);

        Assert.Equal("Wstęp teoretyczny", solution.Steps[0].Title);
        Assert.Equal(StepKind.Theory, solution.Steps[0].Kind);
        Assert.Equal("Dane", solution.Steps[1].Title);
        Assert.Contains(solution.Steps, step => step.Title == "Transmitancja: Uwalniamy od więzów");
        Assert.Contains(solution.Steps, step => step.Title == "Równania stanu: Równanie stanu");
        Assert.Equal("Wynik", solution.Steps[^1].Title);
        Assert.Equal(Enumerable.Range(1, solution.Steps.Count()), solution.Steps.Select(step => step.Number));
        Assert.Empty(solution.Warnings);
    }

    [Fact]
    public void TheResponse_AndTheForce_AreInTheResult()
    {
        Solution solution = Solve(MechanicalExplainerTests.Test1 + "policz: transmitancja, odpowiedź\n");

        string result = UnicodeFormatter.Format(solution.Steps[^1].Formulas[^1]);

        Assert.Contains(solution.Steps, step => step.Title.StartsWith("Odpowiedź: ", StringComparison.Ordinal));
        Assert.Equal("F_k(t) = 24(1 − e^(−t/4))", result);
        Assert.Contains("Dane", solution.Steps.Select(step => step.Title));
        Assert.Contains("k = 3", solution.Steps[1].Formulas.Select(UnicodeFormatter.Format));
    }

    [Fact]
    public void AStateSpaceWithTheDerivativeOfTheInput_IsExplainedInANote()
    {
        Solution solution = Solve(MechanicalExplainerTests.Test1 + "policz: stan\n");

        Assert.Contains(solution.Steps, step => step.Body.ToPlainText().Contains("pochodna (albo całka) wejścia", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("", "Wpisz układ")]
    [InlineData("k x y\nwyjście: y", "Brak wejścia.")]
    [InlineData("q x y\nwejście: x\nwyjście: y", "Linia 1: Nie rozumiem linii „q x y”.")]
    [InlineData("k x y\nb y 0\nwejście: x\nwyjście: y\npolicz: odpowiedź", "Zadanie nie ma wymuszenia.")]
    public void AWrongTask_HasPolishMessages(string text, string expected)
    {
        TaskResult result = Type.Solve(text);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.StartsWith(expected, StringComparison.Ordinal));
    }
}
