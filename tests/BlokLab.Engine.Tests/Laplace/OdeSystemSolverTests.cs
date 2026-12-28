using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Systems of differential equations (LRR-015): every equation transformed, the system in s as a matrix, Cramer's rule,
/// the inverse of every unknown and the check of every equation. The results were worked out by hand (comments).
/// </summary>
public sealed class OdeSystemSolverTests
{
    private static Solution Solve(string text)
    {
        Assert.True(OdeParser.TryParseSystem(text, out OdeSystem? system, out var error), error?.Message);
        Assert.True(OdeSystemSolver.TrySolve(system, out Solution? solution, out string? message), message);
        return solution;
    }

    // 1) x′ = y, y′ = −x: x = cos t, y = −sin t.
    // 2) x + y = 1 + t and x − y = −1/2 + 3/2·e^(−2t): x = 1/4 + t/2 + 3/4·e^(−2t), y = 3/4 + t/2 − 3/4·e^(−2t).
    // 3) x‴ + 6x″ + 11x′ + 6x = 0 with x(0) = 1, x′(0) = x″(0) = 0: x = 3e^(−t) − 3e^(−2t) + e^(−3t), y = x′, z = x″.
    // 4) a chain: x = 1 − e^(−t), y = 1/2 − e^(−t) + 1/2·e^(−2t), z = 1/6 − 1/2·e^(−t) + 1/2·e^(−2t) − 1/6·e^(−3t).
    [Theory]
    [InlineData("x' = y\ny' = -x\nx(0) = 1, y(0) = 0", new[] { "x(t) = cos(t)", "y(t) = -sin(t)" })]
    [InlineData("x' = -x + y\ny' = x - y + 1\nx(0) = 1, y(0) = 0", new[] { "x(t) = 1/2*t + 1/4 + 3/4*e^(-2*t)", "y(t) = 1/2*t + 3/4 - 3/4*e^(-2*t)" })]
    [InlineData("x' = y; y' = z; z' = -6x - 11y - 6z; x(0) = 1; y(0) = 0; z(0) = 0", new[] { "x(t) = 3*e^(-t) - 3*e^(-2*t) + e^(-3*t)", "y(t) = -3*e^(-t) + 6*e^(-2*t) - 3*e^(-3*t)", "z(t) = 3*e^(-t) - 12*e^(-2*t) + 9*e^(-3*t)" })]
    [InlineData("x' = -x + 1; y' = x - 2y; z' = y - 3z", new[] { "x(t) = 1 - e^(-t)", "y(t) = 1/2 - e^(-t) + 1/2*e^(-2*t)", "z(t) = 1/6 - 1/2*e^(-t) + 1/2*e^(-2*t) - 1/6*e^(-3*t)" })]
    public void TheSystem_IsSolved_AndEveryEquationHolds(string text, string[] expected)
    {
        Solution solution = Solve(text);

        string result = TextFormatter.Format(solution.Result);
        foreach (string unknown in expected)
        {
            Assert.Contains(unknown, result, StringComparison.Ordinal);
        }

        SolutionStep check = solution.Steps[^1];
        Assert.Equal(StepKind.Check, check.Kind);
        Assert.Equal("zgodne z każdym równaniem układu", check.Verdict);
        Assert.Equal(expected.Length, check.Formulas.Length);
        Assert.Contains("podstawienie do każdego równania (w dziedzinie s)", solution.VerifiedBy);
    }

    [Theory]
    [InlineData("x' = y\ny' = -x\nx(0) = 1, y(0) = 0", 2)]
    [InlineData("x' = y; y' = z; z' = -6x - 11y - 6z; x(0) = 1; y(0) = 0; z(0) = 0", 3)]
    public void TheSteps_GoEquationByEquation_ThenMatrix_ThenCramer(string text, int count)
    {
        Solution solution = Solve(text);

        Assert.Equal("dane", solution.Steps[0].RuleId);
        Assert.All(solution.Steps.Skip(1).Take(count), step => Assert.StartsWith("Równanie ", step.Title, StringComparison.Ordinal));
        Assert.Equal("uklad.macierz", solution.Steps[count + 1].RuleId);
        SolutionStep cramer = solution.Steps[count + 2];
        Assert.Equal("uklad.cramer", cramer.RuleId);
        Assert.Equal(1 + (2 * count), cramer.Formulas.Length);
        Assert.Contains(solution.Steps, step => step.Title.StartsWith("x(t): ", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDeterminant_OfATwoByTwoSystem_IsExpanded()
    {
        Solution solution = Solve("x' = y\ny' = -x\nx(0) = 1, y(0) = 0");

        // A(s) = [[s, −1], [1, s]]: W(s) = s·s − (−1)·1 = s² + 1.
        SolutionStep cramer = solution.Steps.Single(step => step.RuleId == "uklad.cramer");
        string w = TextFormatter.Format(cramer.Formulas[0]);
        Assert.StartsWith("W(s) = ", w, StringComparison.Ordinal);
        Assert.EndsWith("= s^2 + 1", w, StringComparison.Ordinal);
    }

    [Fact]
    public void ASingularSystem_IsRefused_WithAReason()
    {
        Assert.True(OdeParser.TryParseSystem("x' + y' = 0\nx' + y' = 1", out OdeSystem? system, out _));

        Assert.False(OdeSystemSolver.TrySolve(system, out _, out string? message));
        Assert.Contains("Wyznacznik", message, StringComparison.Ordinal);
    }
}
