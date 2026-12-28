using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The kinds of forcing (LRR-012), two equations each: step, ramp, exponential, sine, cosine, products, resonance (checked
/// by the classical method and by RK45), and the impulse δ(t) with the note about the conditions at 0⁻ and 0⁺.
/// </summary>
public sealed class ForcingKindsTests
{
    private static (OdeTask Task, OdeSolution Solution) Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    // Each result was worked out by hand (the particular solution by undetermined coefficients, the constants from the conditions).
    [Theory]
    [InlineData("x' + 2x = 1(t), x(0) = 0", "x(t) = 1/2 - 1/2*e^(-2*t)")]
    [InlineData("x'' + 3x' + 2x = 2*1(t), x(0) = 1, x'(0) = 0", "x(t) = 1")]
    [InlineData("x' + x = t, x(0) = 0", "x(t) = -1 + t + e^(-t)")]
    [InlineData("x'' + x = t, x(0) = 0, x'(0) = 0", "x(t) = t - sin(t)")]
    [InlineData("x' + x = e^(-2t), x(0) = 1", "x(t) = 2*e^(-t) - e^(-2*t)")]
    [InlineData("x'' + 3x' + 2x = e^(t), x(0) = 0, x'(0) = 0", "x(t) = 1/6*e^(t) - 1/2*e^(-t) + 1/3*e^(-2*t)")]
    [InlineData("x' + x = sin(t), x(0) = 0", "x(t) = 1/2*e^(-t) - 1/2*cos(t) + 1/2*sin(t)")]
    [InlineData("x'' + 2x' + 2x = cos(2t), x(0) = 0, x'(0) = 0", "x(t) = 1/10*e^(-t)*cos(t) - 3/10*e^(-t)*sin(t) - 1/10*cos(2*t) + 1/5*sin(2*t)")]
    [InlineData("x' + x = t e^(-2t), x(0) = 0", "x(t) = e^(-t) - e^(-2*t) - t*e^(-2*t)")]
    [InlineData("x'' + 4x = e^(-t) sin(2t), x(0) = 0, x'(0) = 0", "x(t) = -4/17*cos(2*t) + 1/17*sin(2*t) + 4/17*e^(-t)*cos(2*t) + 1/17*e^(-t)*sin(2*t)")]
    [InlineData("x'' + 9x = cos(3t), x(0) = 0, x'(0) = 0", "x(t) = 1/6*t*sin(3*t)")]
    [InlineData("x'' + x = sin(t), x(0) = 1, x'(0) = 0", "x(t) = cos(t) + 1/2*sin(t) - 1/2*t*cos(t)")]
    public void EveryKind_IsSolved_AndAgreesWithTwoOtherMethods(string text, string expected)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);

        Assert.Equal(expected, TextFormatter.Format(solution.Solution.Result));
        Assert.True(OdeClassical.TrySolve(task.Equation, task.ConditionsOrZero(), 1, out ImmutableArray<ParamTimeTerm> classical, out _, out string? error), error);
        Assert.True(TimeCalculus.Combine(classical.Concat(solution.Result.Select(t => t.WithCoefficient(-t.Coefficient)))).IsEmpty, text);
        Assert.True(OdeRk45.Agrees(task.Equation, task.ConditionsOrZero(), solution.Result), text);
    }

    [Theory]
    [InlineData("x'' + 9x = cos(3t), x(0) = 0, x'(0) = 0")]
    [InlineData("x'' + x = sin(t), x(0) = 1, x'(0) = 0")]
    public void Resonance_GivesTTimesASine(string text)
    {
        (_, OdeSolution solution) = Solve(text);

        Assert.Contains(solution.Result, term => term.Power == 1 && term.Shape != Engine.Laplace.TimeShape.Plain);
    }

    [Theory]
    [InlineData("x' + 2x = δ(t), x(0-) = 0", "x(t) = e^(-2*t)", "x(0+) = x(0-) + 1 = 1")]
    [InlineData("x'' + 3x' + 2x = δ(t), x(0-) = 0, x'(0-) = 0", "x(t) = e^(-t) - e^(-2*t)", "x'(0+) = x'(0-) + 1 = 1")]
    public void TheImpulse_IsExplainedInTheNotes(string text, string expected, string jump)
    {
        (_, OdeSolution solution) = Solve(text);

        SolutionStep note = solution.Solution.Steps.Single(step => step.Kind == StepKind.Notes);
        Assert.Equal(expected, TextFormatter.Format(solution.Solution.Result));
        Assert.Equal(jump, TextFormatter.Format(note.Formulas[0]));
        Assert.Contains("0⁻", note.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains("0⁺", note.Body.ToPlainText(), StringComparison.Ordinal);
    }
}
