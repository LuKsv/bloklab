using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Integro-differential equations (LRR-016): ∫₀ᵗ x(τ)dτ → X(s)/s by W6, the result, and the check by the differentiated
/// equation. The results were worked out by hand (comments).
/// </summary>
public sealed class IntegralOdeSolverTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution;
    }

    // 1) (s + 2 + 1/s)X = 1/s → X = 1/(s + 1)² → x = t·e^(−t).
    // 2) R·i + (1/C)∫i: (1 + 2/s)X = 4/s → X = 4/(s + 2) → x = 4e^(−2t).
    // 3) (s + 3 + 2/s)X = 2/s → X = 2/((s + 1)(s + 2)) → x = 2e^(−t) − 2e^(−2t).
    [Theory]
    [InlineData("x' + 2x + ∫x dt = 1, x(0) = 0", "x(t) = t*e^(-t)")]
    [InlineData("x + 2∫x dt = 4", "x(t) = 4*e^(-2*t)")]
    [InlineData("x' + 3x + 2∫₀ᵗ x(τ)dτ = 2, x(0) = 0", "x(t) = 2*e^(-t) - 2*e^(-2*t)")]
    public void TheEquation_IsSolved_AndCheckedByItsDerivative(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, TextFormatter.Format(solution.Solution.Result));
        SolutionStep check = solution.Solution.Steps[^1];
        Assert.Equal(StepKind.Check, check.Kind);
        Assert.Equal("zgodne z równaniem zróżniczkowanym i z warunkami", check.Verdict);
        Assert.Equal(2, solution.Solution.VerifiedBy.Length);
        Assert.Equal(solution.Transform, solution.Result.Aggregate(Algebra.RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()));
    }

    [Fact]
    public void TheIntegral_GoesToXOverS_ByW6()
    {
        OdeSolution solution = Solve("x' + 2x + ∫x dt = 1, x(0) = 0");

        SolutionStep elements = solution.Solution.Steps.Single(step => step.RuleId == "W6");
        Assert.Contains("(W6)", TextFormatter.Format(elements.Formulas[0]), StringComparison.Ordinal);
        Assert.Contains("X(s)/s", TextFormatter.Format(elements.Formulas[0]), StringComparison.Ordinal);
        Assert.Contains(solution.Solution.Steps, step => step.RuleId == "rownanie.s");
    }

    [Theory]
    [InlineData("x' + ∫x dt = 0, x(0) = 1", "∫x dt")]
    [InlineData("x' + ∫_0^t x(τ) dτ = 0, x(0) = 1", "∫x dt")]
    public void TheIntegral_IsReadInSeveralNotations_AndPrintedBack(string text, string printed)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);

        Assert.Equal(Algebra.RationalFunction.One, task.Equation.Integral);
        Assert.Contains(printed, TaskPrinter.ToText(task), StringComparison.Ordinal);
    }

    [Fact]
    public void TheIntegralOfAnotherFunction_IsRefused()
    {
        Assert.False(OdeParser.TryParse("x' + ∫y dt = 0", out _, out var error));
        Assert.Contains("„y”", error!.Message, StringComparison.Ordinal);
    }
}
