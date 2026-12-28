using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>
/// The inverse transform with three checks (LTR-021, D32): ℒ{f} = F, the coefficients by a second method, and W10/W11 against
/// the values of the result; tasks 1–2 of docs/STYL.md §4 and the functions of the other inverse transform tests.
/// </summary>
public sealed class InverseVerificationTests
{
    private static Solution Explain(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), error?.Message);
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        return solution;
    }

    [Theory]
    [InlineData("F(s) = 2/(s^2(3s+1))", "2t − 6 + 6e^(−t/3)")]
    [InlineData("Y(s) = 2/((s+2)(s-3)^2)", "(2/25)e^(−2t)")]
    public void Tasks1And2_AgreeByThreeMethods(string text, string fragment)
    {
        Solution solution = Explain(text);

        Assert.Contains(fragment, UnicodeFormatter.Format(solution.Result), StringComparison.Ordinal);
        Assert.True(solution.VerifiedBy.Length >= 3, string.Join(", ", solution.VerifiedBy));
        Assert.Contains("transformata wyniku", solution.VerifiedBy);
        Assert.Contains("wartość początkowa i końcowa", solution.VerifiedBy);
        Assert.Empty(solution.Warnings);
    }

    [Theory]
    [InlineData("1/(s+2)")]
    [InlineData("1/((s+1)(s+3))")]
    [InlineData("(2s+12)/(s+2)^2")]
    [InlineData("(s+4)/(s^2+4*s+13)")]
    [InlineData("(s^2+4*s+13)^(-1)")]
    [InlineData("3/(s(s+1))")]
    [InlineData("(s+1)/(s^2(s+2))")]
    [InlineData("5/(s^2+4)")]
    [InlineData("s/((s+1)^3)")]
    [InlineData("4/(s(s^2+2s+5))")]
    public void EveryFunction_AgreesByThreeMethods(string text)
    {
        Solution solution = Explain(text);

        Assert.True(solution.VerifiedBy.Length >= 3, $"{text}: {string.Join(", ", solution.VerifiedBy)}");
        Assert.Equal("transformata wyniku", solution.VerifiedBy[0]);
        Assert.Contains("wartość początkowa i końcowa", solution.VerifiedBy);
        Assert.DoesNotContain(solution.Steps, step => step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void TheValueStep_NamesBothTheorems()
    {
        Solution solution = Explain("3/(s(s+1))");

        SolutionStep values = solution.Steps.Single(step => step.Title == "Sprawdzenie: wartość początkowa i końcowa");
        Assert.Contains("W10", values.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains("W11: f(∞)", values.Body.ToPlainText(), StringComparison.Ordinal);
    }
}
