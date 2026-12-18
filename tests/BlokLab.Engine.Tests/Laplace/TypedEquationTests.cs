using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The step „Dane” shows the equation as typed, then the equation put in order on its own line.</summary>
public class TypedEquationTests
{
    private static OdeTask Parse(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), error?.Message);
        return task;
    }

    private static string[] Given(string text)
    {
        OdeTask task = Parse(text);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), out OdeSolution? solution, out string? error), error);
        return [.. solution.WithTypedEquation(task.Typed).Solution.Steps[0].Formulas.Select(TextFormatter.Format)];
    }

    [Theory]
    [InlineData("x' + x = 1(t)", "x' + x = 1(t)")]
    [InlineData("½(z' + z) = e^(-t)", "1/2*(z' + z) = e^(-t)")]
    [InlineData("x'' + 4x' + 13x = 0", "x'' + 4*x' + 13*x = 0")]
    [InlineData("3x' + e^(-t) + x = 4", "3*x' + e^(-t) + x = 4")]
    [InlineData("dx/dt + 2x = sin(3t)", "dx/dt + 2*x = sin(3*t)")]
    public void TheTypedEquation_KeepsWhatWasTyped(string text, string shown)
    {
        Assert.Equal(shown, TextFormatter.Format(Parse(text).Typed!));
    }

    [Fact]
    public void TheUnitStep_IsShownAsTyped_ThenPutInOrder()
    {
        string[] formulas = Given("x' + x = 1(t), x(0) = 0");

        Assert.Equal("x' + x = 1(t)", formulas[0]);
        Assert.StartsWith("po uporządkowaniu: ", formulas[1], StringComparison.Ordinal);
        Assert.Contains("= 1", formulas[1], StringComparison.Ordinal);
        Assert.DoesNotContain("1(t)", formulas[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AHalfBeforeAParenthesis_IsShownAsTyped_ThenMultipliedOut()
    {
        string[] formulas = Given("½(z' + z) = e^(-t), z(0) = 2");

        Assert.Equal("1/2*(z' + z) = e^(-t)", formulas[0]);
        Assert.StartsWith("po uporządkowaniu: ", formulas[1], StringComparison.Ordinal);
        Assert.DoesNotContain("(z' + z)", formulas[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AnEquationTypedInOrder_IsShownOnce()
    {
        string[] formulas = Given("x' + 2x = 0, x(0) = 1");

        Assert.Equal("x' + 2*x = 0", formulas[0]);
        Assert.DoesNotContain(formulas, formula => formula.StartsWith("po uporządkowaniu", StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutTheTypedForm_TheSolutionIsUnchanged()
    {
        OdeTask task = Parse("x' + x = 1(t), x(0) = 0");
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out _));

        Assert.Same(solution, solution.WithTypedEquation(null));
    }
}
