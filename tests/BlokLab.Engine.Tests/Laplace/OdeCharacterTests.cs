using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The note on the character of the solution (LRR-017): tasks 3–6 of docs/STYL.md and six other equations. Poles,
/// the kind of response, the time constant, ω₀ and ζ, the transient and steady parts and the final value (W11).
/// </summary>
public sealed class OdeCharacterTests
{
    private static (string Body, string[] Formulas) Character(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), task.NotGiven(), DetailLevel.Detailed, out OdeSolution? solution, out string? message), message);
        SolutionStep step = Assert.Single(solution.Solution.Steps, s => s.RuleId == OdeCharacter.RuleId);
        Assert.Equal(StepKind.Notes, step.Kind);
        return (step.Body.ToPlainText(), [.. step.Formulas.Select(TextFormatter.Format)]);
    }

    // Tasks 3–6: z (pole −1, T = 1), x (pole −1/3, T = 3, x(∞) = 4), v (double −2, critical), y (−2 ± 3j, ω₀ = √13).
    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "aperiodyczny", "T = 1/(|s₁|) = 1", "z(∞) = lim")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "aperiodyczny", "T = 1/(|s₁|) = 3", "= 4   (W11)")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "krytyczny", "ζ = 1", "T = 1/2")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "oscylacyjny tłumiony", "σ = -2 , ω_d = 3", "T = 1/(|σ|) = 1/2")]
    // Six others: two real poles, undamped, unstable (real and complex), a pole at zero, third order.
    [InlineData("x'' + 3x' + 2x = 2, x(0) = 0, x'(0) = 0", "ζ > 1", "s1 = -1 , s2 = -2", "x(∞) = lim")]
    [InlineData("x'' + 4x = 0, x(0) = 1, x'(0) = 0", "nietłumiony", "ω0 = 2 , ζ = 0", "nie stosujemy")]
    [InlineData("x' - x = 0, x(0) = 1", "niestabilny", "s1 = 1", "nie ma stanu ustalonego")]
    [InlineData("x'' - 2x' + 5x = 0, x(0) = 1, x'(0) = 0", "oscylacyjny niestabilny", "s^2 - 2*s + 5 = 0", "nie ma stanu ustalonego")]
    [InlineData("x'' + x' = 0, x(0) = 1, x'(0) = 1", "granicy stabilności", "s1 = 0 , s2 = -1", "= 2   (W11)")]
    [InlineData("x''' + 6x'' + 11x' + 6x = 0, x(0) = 1, x'(0) = 0, x''(0) = 0", "stabilny", "s3 = -3", "x(∞) = lim")]
    public void TheNote_DescribesTheCharacter(string text, string kind, string formula, string end)
    {
        (string body, string[] formulas) = Character(text);
        string all = body + " | " + string.Join(" | ", formulas);

        Assert.Contains(kind, body, StringComparison.Ordinal);
        Assert.Contains(formula, all, StringComparison.Ordinal);
        Assert.Contains(end, all, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDampingRatio_OfTask6_IsTwoOverRootThirteen()
    {
        (_, string[] formulas) = Character("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");

        Assert.Contains(formulas, f => f.StartsWith("ω0 = ", StringComparison.Ordinal) && f.Contains("13", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("ζ = 2/", StringComparison.Ordinal) && f.Contains("13", StringComparison.Ordinal));
    }

    [Fact]
    public void TheParts_OfTask4_AreTransientAndSteady()
    {
        (_, string[] formulas) = Character("3x' + e^(-t) + x = 4, x(0+) = 1");

        Assert.Contains("x_ust(t) = 4", formulas);
        Assert.Contains(formulas, f => f.StartsWith("x_przej(t) = ", StringComparison.Ordinal) && f.Contains("e^(", StringComparison.Ordinal));
    }

    [Fact]
    public void AtTheNormalLevel_ThereIsNoNote()
    {
        Assert.True(OdeParser.TryParse("x' + x = 1, x(0) = 0", out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out _));

        Assert.DoesNotContain(solution.Solution.Steps, s => s.RuleId == OdeCharacter.RuleId);
    }
}
