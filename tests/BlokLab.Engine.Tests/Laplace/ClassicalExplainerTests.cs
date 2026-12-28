using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The classical method as a solution to show (LRR-011): every step has a name, formulas and a result.</summary>
public sealed class ClassicalExplainerTests
{
    private static Solution Explain(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeClassical.TryExplain(task.Equation, task.ConditionsOrZero(), out Solution? solution, out string? message), message);
        return solution;
    }

    private static string[] Lines(SolutionStep step) => [.. step.Formulas.Select(TextFormatter.Format)];

    [Fact]
    public void Task5_IsSolvedStepByStep()
    {
        Solution solution = Explain("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");

        Assert.Equal(["Dane", "Równanie charakterystyczne", "Rozwiązanie ogólne równania jednorodnego", "Stałe z warunków początkowych", "Wynik"], solution.Steps.Select(step => step.Title));
        Assert.All(solution.Steps, step => Assert.NotEmpty(step.Formulas));
        Assert.Contains("λ^2 + 4*λ + 4 = 0", Lines(solution.Steps[1]));
        Assert.Contains(Lines(solution.Steps[1]), line => line.Contains("λ = -2 (dwukrotny)", StringComparison.Ordinal));
        Assert.Equal("v_h(t) = C1*e^(-2*t) + C2*t*e^(-2*t)", Lines(solution.Steps[2])[^1]);
        Assert.Contains(Lines(solution.Steps[3]), line => line.Contains("C1 = 2", StringComparison.Ordinal) && line.Contains("C2 = 8", StringComparison.Ordinal));
        Assert.Contains("metoda operatorowa (transformata Laplace’a)", solution.VerifiedBy);
        Assert.Contains("podstawienie do równania", solution.VerifiedBy);
    }

    [Fact]
    public void Task6_HasTheComplexPair()
    {
        Solution solution = Explain("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");

        Assert.Contains(Lines(solution.Steps[1]), line => line.Contains("λ = -2 ± j·3", StringComparison.Ordinal));
        Assert.Contains("cos(3*t)", Lines(solution.Steps[2])[^1], StringComparison.Ordinal);
        Assert.Contains("sin(3*t)", Lines(solution.Steps[2])[^1], StringComparison.Ordinal);
        Assert.Equal(StepKind.Result, solution.Steps[^1].Kind);
        Assert.Equal(2, solution.VerifiedBy.Length);
    }

    [Fact]
    public void AForcedEquation_HasTheParticularSolution()
    {
        Solution solution = Explain("x'' + 4x = sin(2t), x(0) = 0, x'(0) = 0");

        SolutionStep particular = solution.Steps.Single(step => step.Title == "Całka szczególna metodą przewidywań");
        Assert.Contains("x_p(t) = A1*t*cos(2*t) + A2*t*sin(2*t)", Lines(particular));
        Assert.Contains(Lines(particular), line => line.StartsWith("x_p(t) = -1/4*t*cos(2*t)", StringComparison.Ordinal));
        Assert.Equal(2, solution.VerifiedBy.Length);
    }
}
