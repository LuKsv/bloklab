using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Mistakes;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Typical mistakes of a student (LRR-021): every wrong answer below was computed by hand, with the mistake made on
/// purpose, for the tasks 1–6 of set 1; the diagnosis names the mistake and describes it in Polish.
/// </summary>
public sealed class MistakeDiagnosisTests
{
    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    private static MistakeReport Ode(string task, string answer)
    {
        Assert.True(OdeParser.TryParse(task, out OdeTask? parsed, out var error), error?.Message);
        return MistakeDiagnosis.Diagnose(parsed, T(answer));
    }

    private static MistakeReport Inverse(string task, string answer)
    {
        Assert.True(TaskSFunctionParser.TryParse(task, out SFunctionTask? parsed, out ParseError? error), error?.Message);
        return MistakeDiagnosis.Diagnose(parsed, T(answer));
    }

    private static void Recognised(MistakeReport report, MistakeKind kind)
    {
        Assert.False(report.Correct);
        Mistake mistake = Assert.Single(report.Mistakes, m => m.Kind == kind);
        Assert.False(string.IsNullOrWhiteSpace(mistake.Description));
        Assert.Contains(mistake.Description, report.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("F(s) = 2/(s^2(3s+1))", "3t - 9 + 9e^(-t/3)", MistakeKind.LostConstant)]
    [InlineData("F(s) = 2/(s^2(3s+1))", "2t - 6 + 6e^(t/3)", MistakeKind.PoleSign)]
    [InlineData("Y(s) = 2/((s+2)(s-3)^2)", "1/25·e^(-2t) + 1/5·t·e^(3t) - 1/25·e^(3t)", MistakeKind.LostConstant)]
    [InlineData("Y(s) = 2/((s+2)(s-3)^2)", "2/25·e^(2t) + 2/5·t·e^(-3t) - 2/25·e^(-3t)", MistakeKind.PoleSign)]
    [InlineData("F(s) = 1/(s+1)^3", "t^2·e^(-t)", MistakeKind.MissingFactorial)]
    public void Originals_TheMistakeIsRecognised(string task, string answer, MistakeKind kind) =>
        Recognised(Inverse(task, answer), kind);

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "2t·e^(-t)", MistakeKind.LostCondition)]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "2t·e^(-t) - 2e^(-t)", MistakeKind.ConditionSign)]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "2t·e^(t) + 2e^(t)", MistakeKind.PoleSign)]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "11/6·e^(-t/3) + 1/2·e^(-t)", MistakeKind.ConstantWithoutS)]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "4 - 9/2·e^(-t/3) + 1/2·e^(-t)", MistakeKind.LostCondition)]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "4 - 11/2·e^(-t/3) + 1/2·e^(-t)", MistakeKind.ConditionSign)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "4e^(-2t) + 2t·e^(-2t)", MistakeKind.SwappedConditions)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "2e^(-2t) + 4t·e^(-2t)", MistakeKind.LostCondition)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "2e^(2t) + 8t·e^(2t)", MistakeKind.PoleSign)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "e^(-2t)·cos(3t) + 2e^(-2t)·sin(3t)", MistakeKind.CompletingSquare)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "e^(-2t)·cos(3t)", MistakeKind.CompletingSquare)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "5/3·e^(-2t)·sin(3t)", MistakeKind.SwappedConditions)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "e^(2t)·cos(3t) + 2/3·e^(2t)·sin(3t)", MistakeKind.PoleSign)]
    public void Equations_TheMistakeIsRecognised(string task, string answer, MistakeKind kind) =>
        Recognised(Ode(task, answer), kind);

    [Fact]
    public void CorrectAnswers_HaveNoMistakes()
    {
        MistakeReport ode = Ode("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "2e^(-2t) + 8t·e^(-2t)");
        MistakeReport inverse = Inverse("F(s) = 2/(s^2(3s+1))", "2t - 6 + 6e^(-t/3)");

        Assert.True(ode.Correct);
        Assert.Empty(ode.Mistakes);
        Assert.True(inverse.Correct);
        Assert.Empty(inverse.Mistakes);
    }

    [Fact]
    public void AnUnknownMistake_IsWrong_WithoutAGuess()
    {
        MistakeReport report = Ode("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "7e^(-5t)");

        Assert.False(report.Correct);
        Assert.Empty(report.Mistakes);
        Assert.False(string.IsNullOrWhiteSpace(report.Message));
    }
}
