using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>Multiple poles by the derivative formula with e^(st), and the second way by partial fractions (LTR-012).</summary>
public sealed class MultiplePoleTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // Tasks 1 and 2 of set 1 (docs/STYL.md §4), a triple pole, two double poles, a quadruple pole.
    public static TheoryData<string, string> Functions() => new()
    {
        { "2/(s^2*(3*s+1))", "2t - 6 + 6e^(-t/3)" },
        { "2/((s+2)*(s-3)^2)", "2/25·e^(-2t) + 2/5·t·e^(3t) - 2/25·e^(3t)" },
        { "1/(s+1)^3", "1/2·t^2·e^(-t)" },
        { "1/(s^3*(s+1))", "1/2·t^2 - t + 1 - e^(-t)" },
        { "1/(s^2*(s+1)^2)", "t - 2 + t·e^(-t) + 2e^(-t)" },
        { "1/s^4", "1/6·t^3" },
        { "1/(s^2*(s^2-1))", "-t + 1/2·e^t - 1/2·e^(-t)" },
    };

    [Theory]
    [MemberData(nameof(Functions))]
    public void MultiplePoles_GiveTheOriginal_AndBothWaysAgree(string image, string expected)
    {
        Assert.True(ResidueInverse.TryExplain(R(image), out Solution? solution, out string? message), message);
        Assert.True(ResidueInverse.TrySolve(R(image), out _, out _, out TimeExpr? original, out _));
        Assert.Equal(T(expected), original);
        SolutionStep second = solution.Steps.Single(step => step.Title == "druga droga: ułamki proste i tablica");
        Assert.Equal("zgodne z wynikiem metody residuów", second.Verdict);
        Assert.Contains(solution.Steps, step => step.RuleId == "laplace.residues.multiple");
    }

    [Fact]
    public void Task1_DifferentiatesWithTheQuotientRule()
    {
        Assert.True(ResidueInverse.TryExplain(R("2/(s^2*(3*s+1))"), out Solution? solution, out _));
        SolutionStep step = solution.Steps.Single(s => s.Title.StartsWith("Residuum w s₁", StringComparison.Ordinal));
        string formulas = string.Join(" | ", step.Formulas.Select(TextFormatter.Format));
        Assert.Contains("cancel(s^2)", formulas, StringComparison.Ordinal);
        Assert.Contains("d/ds", formulas, StringComparison.Ordinal);
        Assert.EndsWith("= 3*t - 9", formulas, StringComparison.Ordinal);
        Assert.Contains("1/1! = 1", step.Body.ToPlainText(), StringComparison.Ordinal);
        SolutionStep notes = solution.Steps.Single(s => s.Kind == StepKind.Notes);
        Assert.Contains("1/1! = 1", notes.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains("1/0! = 1", notes.Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Task2_HasTheTwoFifths()
    {
        Assert.True(ResidueInverse.TryExplain(R("2/((s+2)*(s-3)^2)"), out Solution? solution, out _));
        Assert.Contains("2/5*t*e^(3*t)", TextFormatter.Format(solution.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void ATripleePole_DividesByTwoFactorial()
    {
        Assert.True(ResidueInverse.TryExplain(R("1/(s+1)^3"), out Solution? solution, out _));
        SolutionStep step = solution.Steps.Single(s => s.RuleId == "laplace.residues.multiple");
        Assert.Contains("2! = 2", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Equal(4, step.Formulas.Length);
    }

    [Fact]
    public void TermsThatVanishInTheLimit_AreNamed()
    {
        Assert.True(ResidueInverse.TryExplain(R("1/(s^2*(s^2-1))"), out Solution? solution, out _));
        SolutionStep step = solution.Steps.Single(s => s.RuleId == "laplace.residues.multiple");
        Assert.Contains("znikają składniki z t⁰", step.Body.ToPlainText(), StringComparison.Ordinal);
    }
}
