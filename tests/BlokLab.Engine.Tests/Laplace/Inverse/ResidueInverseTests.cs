using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>The inverse transform by residues with e^(st), simple poles in the style of the classes (LTR-011).</summary>
public sealed class ResidueInverseTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // Simple poles: tasks 4 and 6 of set 1 (docs/STYL.md §4) and ten others, rational, irrational and complex.
    public static TheoryData<string, string> SimplePoles() => new()
    {
        { "(3*s^2+6*s+4)/(s*(s+1)*(3*s+1))", "4 - 7/2·e^(-t/3) + 1/2·e^(-t)" },
        { "(s+4)/(s^2+4*s+13)", "e^(-2t)·cos(3t) + 2/3·e^(-2t)·sin(3t)" },
        { "1/((s+1)*(s+2))", "e^(-t) - e^(-2t)" },
        { "(s+3)/(s*(s+1)*(s+2))", "3/2 - 2e^(-t) + 1/2·e^(-2t)" },
        { "1/(s^2-2)", "sqrt(2)/4·e^(sqrt(2)t) - sqrt(2)/4·e^(-sqrt(2)t)" },
        { "1/(s^2+2*s-1)", "sqrt(2)/4·e^((-1+sqrt(2))t) - sqrt(2)/4·e^((-1-sqrt(2))t)" },
        { "s/(s^2-3)", "1/2·e^(sqrt(3)t) + 1/2·e^(-sqrt(3)t)" },
        { "5/(s*(s^2+2*s+5))", "1 - e^(-t)·cos(2t) - 1/2·e^(-t)·sin(2t)" },
        { "1/(s^2+2)", "sqrt(2)/2·sin(sqrt(2)t)" },
        { "(2*s+1)/(s*(s-1))", "-1 + 3e^t" },
        { "1/(s^3-s)", "-1 + 1/2·e^t + 1/2·e^(-t)" },
        { "(s^2+1)/((s+1)*(s+2)*(s+3))", "e^(-t) - 5e^(-2t) + 5e^(-3t)" },
    };

    [Theory]
    [MemberData(nameof(SimplePoles))]
    public void SimplePoles_GiveTheOriginal_AndTheChecksPass(string image, string expected)
    {
        Assert.True(ResidueInverse.TryExplain(R(image), out Solution? solution, out string? message), message);
        Assert.True(ResidueInverse.TrySolve(R(image), out _, out var poles, out TimeExpr? original, out _));
        Assert.All(poles, pole => Assert.Equal(1, pole.Multiplicity));
        Assert.Equal(T(expected), original);
        Assert.All(solution.Steps.Where(step => step.Kind == StepKind.Check), step => Assert.StartsWith("zgodne", step.Verdict, StringComparison.Ordinal));
        Assert.Contains(solution.Steps, step => step.Kind == StepKind.Result);
    }

    [Fact]
    public void Task1_ListsThePoles_AndCrossesOutTheFactor()
    {
        Assert.True(ResidueInverse.TryExplain(R("2/(s^2*(3*s+1))"), out Solution? solution, out string? message), message);
        SolutionStep poles = solution.Steps.Single(step => step.Title == "Metoda residuów: bieguny");
        Assert.Contains("s₁ = 0, n₁ = 2; s₂ = −1/3, n₂ = 1", poles.Body.ToPlainText(), StringComparison.Ordinal);
        SolutionStep simple = solution.Steps.Single(step => step.Title.StartsWith("Residuum w s₂", StringComparison.Ordinal));
        Assert.Contains("cancel(", TextFormatter.Format(simple.Formulas[0]), StringComparison.Ordinal);
        Assert.EndsWith("= 9*e^(-t/3)", TextFormatter.Format(simple.Formulas[0]), StringComparison.Ordinal);
        Assert.Equal(T("2t - 6 + 6e^(-t/3)"), ResidueInverse.TrySolve(R("2/(s^2*(3*s+1))"), out _, out _, out TimeExpr? original, out _) ? original : null);
        Assert.Contains(solution.Steps, step => step.Title == "Stała przed ułamkiem");
    }

    [Fact]
    public void AnImproperFunction_GivesAnImpulse()
    {
        Assert.True(ResidueInverse.TryExplain(R("(s+2)/(s+1)"), out _, out string? message), message);
        Assert.True(ResidueInverse.TrySolve(R("(s+2)/(s+1)"), out _, out _, out TimeExpr? original, out _));
        Assert.Equal(T("δ(t) + e^(-t)"), original);
    }

    [Fact]
    public void AnInexactDenominator_GetsApproximateValues()
    {
        // The exact method refuses; the explanation switches to numeric poles (LTR-018).
        Assert.False(ResidueInverse.TrySolve(R("1/(s^3+s+1)"), out _, out _, out _, out string? message));
        Assert.Contains("przybliżone", message, StringComparison.Ordinal);
        Assert.True(ResidueInverse.TryExplain(R("1/(s^3+s+1)"), out Solution? solution, out message), message);
        Assert.Contains("przybliżone", solution.Method, StringComparison.Ordinal);
    }

    private static string Unicode(SolutionStep step) => string.Join(" ", step.Formulas.Select(UnicodeFormatter.Format));
}
