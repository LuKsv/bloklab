using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The equation put in order before the transform (LRR-023): tasks 3–4 need a step, tasks 5–6 do not, wrong ones are refused.</summary>
public sealed class OdeNormalizationTests
{
    private static LinearOde Ode(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        return task.Equation;
    }

    private static RationalFunction[] Numbers(params int[] values) => [.. values.Select(value => RationalFunction.Constant(value))];

    [Fact]
    public void Task3_BothSidesAreMultipliedBy2()
    {
        LinearOde ode = Ode("1/2(dz/dt + z) = e^(-t), z(0+) = 2");

        Assert.True(OdeNormalization.TryExplain(ode, 2, out LinearOde normalized, out SolutionStep? step));

        Assert.Equal(2, OdeNormalization.Multiplier(ode));
        Assert.Equal(Numbers(1, 1), normalized.Coefficients);
        Assert.Equal(Ode("z' + z = 2e^(-t)").Forcing, normalized.Forcing);
        Assert.Equal("Porządkujemy równanie", step.Title);
        Assert.Equal(2, step.Number);
        Assert.Contains("Mnożę obie strony przez 2", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Equal("dz/dt + z = 2*e^(-t)", TextFormatter.Format(step.Formulas[^1]));
    }

    [Fact]
    public void Task4_TheTermWithoutTheUnknown_GoesToTheRight()
    {
        LinearOde ode = Ode("3x' + e^(-t) + x = 4, x(0+) = 1");

        Assert.True(OdeNormalization.TryExplain(ode, 2, out LinearOde normalized, out SolutionStep? step));

        Assert.Equal(Numbers(1, 3), normalized.Coefficients);
        Assert.Equal(ode.Forcing, normalized.Forcing);
        Assert.Contains("przenoszę na prawą stronę", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Mnożę", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Equal(2, step.Formulas.Length);
        Assert.Equal("3*x' + e^(-t) + x = 4", TextFormatter.Format(step.Formulas[0]));
        Assert.Equal("3*x' + x = 4 - e^(-t)", TextFormatter.Format(step.Formulas[1]));
    }

    [Fact]
    public void TheUnknownOnTheRight_GoesToTheLeft()
    {
        Assert.True(OdeNormalization.TryExplain(Ode("2x'' = -8x + 4"), 2, out LinearOde normalized, out _));

        Assert.Equal(Numbers(8, 0, 2), normalized.Coefficients);
        Assert.Empty(normalized.Left.Where(term => !term.IsUnknown));
    }

    [Theory]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0")]
    [InlineData("x' + a*x = 1")]
    public void AnOrderedEquation_NeedsNoStep(string text)
    {
        LinearOde ode = Ode(text);

        Assert.False(OdeNormalization.TryExplain(ode, 2, out LinearOde normalized, out SolutionStep? step));

        Assert.Same(ode, normalized);
        Assert.Null(step);
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1")]
    public void Tasks3And4_GetTheStepAfterTheData_AndAreCheckedOnTheTypedEquation(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);

        var steps = solution.Solution.Steps;
        Assert.Equal(9, steps.Length);
        Assert.Equal(["Dane", "Porządkujemy równanie"], steps.Take(2).Select(step => step.Title));
        Assert.Equal(Enumerable.Range(1, 9), steps.Select(step => step.Number));
        Assert.Empty(solution.Solution.Warnings);
        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        string typed = TextFormatter.Format(task.Equation.ToMathNode());
        Assert.Equal(typed, TextFormatter.Format(steps[0].Formulas[0]));
        Assert.DoesNotContain("Mnożymy obie strony", steps[4].Body.ToPlainText(), StringComparison.Ordinal);
        string check = string.Join(" | ", steps[^1].Formulas.Select(TextFormatter.Format));
        Assert.Contains(typed.Split(" = ")[1], check, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "Mnożę obie strony przez 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "Wyrazy bez niewiadomej przenoszę na prawą stronę")]
    public void TheWrittenSolution_KeepsTheCommentOfTheOrdering(string text, string comment)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out _));

        string written = SolutionTextWriter.Write(solution.Solution);
        Assert.Contains("2. Porządkujemy równanie", written, StringComparison.Ordinal);
        Assert.Contains(comment, written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0")]
    public void Tasks5And6_HaveNoOrderingStep(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out _));

        Assert.Equal(8, solution.Solution.Steps.Length);
        Assert.DoesNotContain(solution.Solution.Steps, step => step.Title == "Porządkujemy równanie");
    }

    [Fact]
    public void AParameter_IsNotMultipliedAway() =>
        Assert.Equal(1, OdeNormalization.Multiplier(Ode("x'/a + x = 1")));

    [Theory]
    [InlineData("x*x' + x = 0", "mnożona przez niewiadomą")]
    [InlineData("x^2 + x' = 0", "w potędze")]
    [InlineData("x' + sin(x) = 0", "argumentem funkcji sin")]
    [InlineData("x' + 1/x = 0", "dzielenie przez niewiadomą")]
    [InlineData("t*x' + x = 0", "zależy od czasu t")]
    [InlineData("x' + e^(-t)x = 0", "zależy od czasu t")]
    public void ANonlinearOrVariableEquation_IsRefused_WithTheReason(string text, string reason)
    {
        Assert.False(OdeParser.TryParse(text, out _, out _));

        TaskProblem? problem = TaskDiagnostics.Check(text);

        Assert.NotNull(problem);
        Assert.StartsWith("Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach", problem.Message, StringComparison.Ordinal);
        Assert.Contains(reason, problem.Message, StringComparison.Ordinal);
    }
}
