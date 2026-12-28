using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Derivatives of the forcing on the right side (LRR-014): a named input u = … with u′, u″ in the equation, the transform
/// with the values u(0⁺), the note for 1(t), checked by the classical method and by RK45.
/// </summary>
public sealed class InputDerivativeTests
{
    private static (OdeTask Task, OdeSolution Solution) Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    // Worked out by hand: u′ + u for t > 0 is the forcing; the particular solution by undetermined coefficients.
    // 1) u = 1(t): u′ = 0 for t > 0, x″ + 3x′ + 2x = 1 → x = 1/2 − e^(−t) + 1/2·e^(−2t).
    // 2) u = t: u′ + u = 1 + t, x′ + 2x = 1 + t → x = 1/4 + t/2 − 1/4·e^(−2t).
    // 3) u = e^(−t): u″ + u = 2e^(−t), x″ + 4x = 2e^(−t) → x = 2/5·e^(−t) − 2/5·cos 2t + 1/5·sin 2t.
    [Theory]
    [InlineData("x'' + 3x' + 2x = u' + u, u = 1(t), x(0) = 0, x'(0) = 0", "x(t) = 1/2 - e^(-t) + 1/2*e^(-2*t)")]
    [InlineData("x' + 2x = u' + u, u(t) = t, x(0) = 0", "x(t) = 1/4 + 1/2*t - 1/4*e^(-2*t)")]
    [InlineData("x'' + 4x = u'' + u, u = e^(-t), x(0) = 0, x'(0) = 0", "x(t) = 2/5*e^(-t) - 2/5*cos(2*t) + 1/5*sin(2*t)")]
    public void TheEquation_IsSolved_AndAgreesWithTwoOtherMethods(string text, string expected)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);

        Assert.Equal(expected, TextFormatter.Format(solution.Solution.Result));
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        Assert.True(OdeClassical.TrySolve(task.Equation, task.ConditionsOrZero(), 1, out ImmutableArray<ParamTimeTerm> classical, out _, out string? error), error);
        Assert.True(TimeCalculus.Combine(classical.Concat(solution.Result.Select(t => t.WithCoefficient(-t.Coefficient)))).IsEmpty, text);
        Assert.True(OdeRk45.Agrees(task.Equation, task.ConditionsOrZero(), solution.Result), text);
    }

    [Theory]
    [InlineData("x'' + 3x' + 2x = u' + u, u = 1(t), x(0) = 0, x'(0) = 0", "u'(t) = 0", "u(0+) = 1", true)]
    [InlineData("x' + 2x = u' + u, u(t) = t, x(0) = 0", "u'(t) = 1", "u(0+) = 0", false)]
    [InlineData("x'' + 4x = u'' + u, u = e^(-t), x(0) = 0, x'(0) = 0", "u''(t) = e^(-t)", "u'(0+) = -1", true)]
    public void TheNotes_ShowTheDerivativesAndTheValuesAtZeroPlus(string text, string derivative, string value, bool jump)
    {
        (_, OdeSolution solution) = Solve(text);

        SolutionStep note = Assert.Single(solution.Solution.Steps, s => s.RuleId == OdeInputNote.RuleId);
        Assert.Equal(StepKind.Notes, note.Kind);
        string[] formulas = [.. note.Formulas.Select(TextFormatter.Format)];
        Assert.Contains(formulas, f => f.StartsWith(derivative, StringComparison.Ordinal));
        Assert.Contains(value, formulas);
        Assert.Equal(jump, note.Body.ToPlainText().Contains("impuls δ(t)", StringComparison.Ordinal));
        Assert.Contains("0⁺", note.Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutADerivativeOfTheInput_ThereIsNoNote()
    {
        (_, OdeSolution solution) = Solve("x' + x = u, u = 1(t), x(0) = 0");

        Assert.Equal("x(t) = 1 - e^(-t)", TextFormatter.Format(solution.Solution.Result));
        Assert.DoesNotContain(solution.Solution.Steps, s => s.RuleId == OdeInputNote.RuleId);
    }

    [Fact]
    public void TheLeibnizNotation_WorksForTheInput()
    {
        (_, OdeSolution solution) = Solve("x' + 2x = du/dt + u, u(t) = t, x(0) = 0");

        Assert.Equal("x(t) = 1/4 + 1/2*t - 1/4*e^(-2*t)", TextFormatter.Format(solution.Solution.Result));
    }

    [Fact]
    public void ConditionsAtZeroMinus_WithAJump_AskForZeroPlus()
    {
        Assert.False(OdeParser.TryParse("x'' + 3x' + 2x = u' + u, u = 1(t), x(0-) = 0, x'(0-) = 0", out _, out var error));
        Assert.Contains("0+", error!.Message, StringComparison.Ordinal);
    }
}
