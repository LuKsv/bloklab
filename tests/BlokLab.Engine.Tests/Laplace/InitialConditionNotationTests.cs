using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The notations of the initial conditions (LWE-006): every way of writing x(0⁺) and x′(0⁺), the missing, extra and contradictory ones.</summary>
public sealed class InitialConditionNotationTests
{
    private static OdeTask Parse(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), $"{text}: {error?.Message}");
        return task;
    }

    [Theory]
    [InlineData("z(0)=2")]
    [InlineData("z(0+)=2")]
    [InlineData("z(0⁺)=2")]
    [InlineData("z(0) = 2")]
    public void TheValue_IsRead(string condition)
    {
        OdeTask task = Parse("z' + z = 0, " + condition);

        Assert.Equal(RationalFunction.Constant(2), task.Conditions[0]);
    }

    [Theory]
    [InlineData("v'(0)=4")]
    [InlineData("dv(0+)/dt = 4")]
    [InlineData("dv/dt(0)=4")]
    [InlineData("v'(0⁺) = 4")]
    [InlineData("v′(0) = 4")]
    [InlineData("d^1v(0)/dt^1 = 4")]
    public void TheDerivative_IsRead(string condition)
    {
        OdeTask task = Parse("v'' + 4v' + 4v = 0, v(0) = 2, " + condition);

        Assert.Equal([RationalFunction.Constant(2), RationalFunction.Constant(4)], task.ConditionsOrZero());
        Assert.Empty(task.NotGiven());
    }

    [Fact]
    public void ANumberedLeibnizDerivative_WithThePointInside_IsRead()
    {
        OdeTask task = Parse("x'' + x = 0, x(0) = 1, d1x(0+)/dt1 = 5");

        Assert.Equal(RationalFunction.Constant(5), task.Conditions[1]);
    }

    [Fact]
    public void ASemicolon_SeparatesTheConditionsToo()
    {
        OdeTask task = Parse("v'' + 4v' + 4v = 0; v(0) = 2; v'(0) = 4");

        Assert.Equal(2, task.Conditions.Count);
    }

    [Fact]
    public void AMissingCondition_IsZero_WithANoteInTheSolution()
    {
        OdeTask task = Parse("y'' + y = 0, y(0) = 1");

        Assert.Equal([1], task.NotGiven());
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), out OdeSolution? solution, out string? message), message);
        string text = string.Join("\n", solution.Solution.Steps.Select(step => step.Body.ToPlainText()));
        Assert.Contains("nie podano, więc przyjmujemy go równe 0", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x' + x = 0, x(0) = 1, x'(0) = 2", "Usuń ten warunek")]
    [InlineData("x' + x = 0, x(0) = 1, x(0+) = 2", "dwa razy")]
    [InlineData("x'' + x = 0, x(0+) = 1, x'(0-) = 0", "tej samej chwili")]
    [InlineData("x' + x = 0, x(1) = 1", "t = 0")]
    public void ExtraOrContradictoryConditions_AreAPolishError(string text, string part)
    {
        Assert.False(OdeParser.TryParse(text, out _, out var error));
        Assert.Contains(part, error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheInstant0Minus_IsKept()
    {
        Assert.Equal(ConditionInstant.BeforeStart, Parse("x' + x = 0, x(0-) = 1").Instant);
    }
}
