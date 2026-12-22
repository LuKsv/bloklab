using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>Complex poles by completing the square and the table (LTR-014).</summary>
public sealed class CompletingSquareTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    public static TheoryData<string, string> Functions() => new()
    {
        { "(s+4)/(s^2+4*s+13)", "e^(-2t)·cos(3t) + 2/3·e^(-2t)·sin(3t)" },
        { "1/(s^2+2*s+3)", "sqrt(2)/2·e^(-t)·sin(sqrt(2)t)" },
        { "(s+1)/(s^2+2)", "cos(sqrt(2)t) + sqrt(2)/2·sin(sqrt(2)t)" },
        { "5/(s*(s^2+2*s+5))", "1 - e^(-t)·cos(2t) - 1/2·e^(-t)·sin(2t)" },
        { "1/(s^2+1)^2", "1/2·sin(t) - 1/2·t·cos(t)" },
        { "s/(s^2+1)^2", "1/2·t·sin(t)" },
        { "(s+1)/(s^2+2*s+2)^2", "1/2·t·e^(-t)·sin(t)" },
        { "1/(s^2+2)^2", "sqrt(2)/8·sin(sqrt(2)t) - 1/4·t·cos(sqrt(2)t)" },
    };

    [Theory]
    [MemberData(nameof(Functions))]
    public void ComplexFactors_GiveTheOriginal_AndTheChecksPass(string image, string expected)
    {
        Assert.True(CompletingSquare.TryExplain(R(image), out Solution? solution, out string? message), message);
        Assert.Equal(T(expected), Original(solution));
        Assert.All(solution.Steps.Where(step => step.Kind == StepKind.Check), step => Assert.StartsWith("zgodne", step.Verdict, StringComparison.Ordinal));
    }

    [Fact]
    public void Task6_ShowsTheSquare_TheSplitAndT9T10()
    {
        Assert.True(CompletingSquare.TryExplain(R("(s+4)/(s^2+4*s+13)"), out Solution? solution, out _));
        string square = TextFormatter.Format(solution.Steps.Single(step => step.Title == "Dopełnienie do kwadratu").Formulas[0]);
        Assert.EndsWith("= (s + 2)^2 + 3^2", square, StringComparison.Ordinal);
        string split = TextFormatter.Format(solution.Steps.Single(step => step.Title == "Rozdzielenie licznika").Formulas[0]);
        Assert.EndsWith("= (s + 2)/((s + 2)^2 + 3^2) + 2/((s + 2)^2 + 3^2)", split, StringComparison.Ordinal);
        Assert.Contains("T9", solution.Steps.Single(step => step.Title == "Dopasowanie do tablicy").Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains(solution.Steps, step => step.Title == "metoda residuów" && step.Verdict == "zgodne z wynikiem metody residuów");
    }

    [Fact]
    public void ADoubleFactor_UsesT13AndT14()
    {
        Assert.True(CompletingSquare.TryExplain(R("1/(s^2+1)^2"), out Solution? solution, out _));
        Assert.Contains("T13", solution.Steps.Single(step => step.Title == "Dopasowanie do tablicy").Body.ToPlainText(), StringComparison.Ordinal);
    }

    private static TimeExpr Original(Solution solution)
    {
        string text = TextFormatter.Format(((MathNode.Equation)solution.Result).Sides[^1]);
        return T(text);
    }
}
