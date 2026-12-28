using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The block „Sprawdzenie” as in the user's solutions (LRR-007): x(0⁺) from the result, the derivative written out, „zgodne” at each condition.</summary>
public sealed class CheckStepTests
{
    private static SolutionStep Check(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution.Solution.Steps.Single(step => step.RuleId == "sprawdzenie");
    }

    private static string[] Lines(SolutionStep step) => [.. step.Formulas.Select(TextFormatter.Format)];

    [Theory]
    [InlineData("½(z' + z) = e^(-t), z(0+) = 2", 1)]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", 1)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", 2)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", 2)]
    public void EveryCondition_IsMarkedAgreeing(string task, int conditions)
    {
        SolutionStep check = Check(task);

        Assert.Equal(conditions, Lines(check).Count(line => line.Contains("zgodne z warunkiem początkowym", StringComparison.Ordinal)));
        Assert.DoesNotContain(Lines(check), line => line.Contains("niezgodne", StringComparison.Ordinal));
        Assert.Null(check.Verdict);
    }

    [Fact]
    public void Task3_StartsWithZAtZero()
    {
        string first = Lines(Check("½(z' + z) = e^(-t), z(0+) = 2"))[0];

        Assert.StartsWith("z(0+) = ", first, StringComparison.Ordinal);
        Assert.Contains("= 2", first, StringComparison.Ordinal);
    }

    [Fact]
    public void Task5_WritesTheDerivativeByTheProductRule()
    {
        SolutionStep check = Check("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4");
        string derivative = Lines(check).First(line => line.StartsWith("v'(t) = ", StringComparison.Ordinal));

        // v = 2e^(−2t) + 8te^(−2t): v′ = −4e^(−2t) + 8e^(−2t) − 16te^(−2t) = 4e^(−2t) − 16te^(−2t).
        Assert.Equal(2, derivative.Count(c => c == '='));
        Assert.Contains("(f·g)′ = f′·g + f·g′", check.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains(Lines(check), line => line.StartsWith("v'(0+)", StringComparison.Ordinal) && line.Contains("= 4", StringComparison.Ordinal));
    }

    [Fact]
    public void Task6_HasTheDerivativeAndBothConditions()
    {
        string[] lines = Lines(Check("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0"));

        Assert.Contains(lines, line => line.StartsWith("y'(t) = ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("y(0+)", StringComparison.Ordinal) && line.Contains("= 1", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("y'(0+)", StringComparison.Ordinal) && line.Contains("= 0", StringComparison.Ordinal));
    }

    [Fact]
    public void TheProductRule_KeepsTheTermsBeforeAdding()
    {
        // (t·e^(−2t))′ = e^(−2t) − 2t·e^(−2t): two terms, nothing combined.
        ParamTimeTerm te = new(Algebra.RationalFunction.One, 1, Algebra.RationalFunction.Constant(new Algebra.BigRational(-2)));

        Assert.Equal(2, TimeCalculus.ProductRule([te]).Length);
        Assert.Equal(TimeCalculus.Derivative([te]), TimeCalculus.Combine(TimeCalculus.ProductRule([te])));
    }
}
