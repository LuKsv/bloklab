using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>„Znajdź oryginał” from the typed F(s) (LDZ-006): tasks 1–2 of the set (docs/STYL.md §2), a delay and the Polish messages.</summary>
public sealed class OriginalExplainerTests
{
    private static SFunctionTask Task(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), error?.Message);
        return task;
    }

    private static Solution Explain(string text)
    {
        Assert.True(OriginalExplainer.TryExplain(Task(text), out Solution? solution, out string? message), message);
        return solution;
    }

    private static TimeExpr Time(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    [Fact]
    public void Task1_GivesTheOriginalOfTheSet()
    {
        Solution solution = Explain("F(s) = 2/(s^2(3s+1))");

        Assert.Equal("f (t) = 2*t - 6 + 6*e^(-t/3)", TextFormatter.Format(solution.Result!));
        Assert.True(PropertyTransform.TryTransform(Time("-6 + 2t + 6e^(-t/3)"), out DelayedImage? image));
        Assert.Equal(Task("2/(s^2(3s+1))").Function, image.Function);
        Assert.Contains(solution.Steps, step => step.Kind == StepKind.Check);
    }

    [Fact]
    public void Task2_GivesTheOriginalOfTheSet()
    {
        Solution solution = Explain("Y(s) = 2/((s+2)(s-3)^2)");

        Assert.Equal("f (t) = 2/5*t*e^(3*t) - 2/25*e^(3*t) + 2/25*e^(-2*t)", TextFormatter.Format(solution.Result!));
        Assert.True(PropertyTransform.TryTransform(Time("2/25 e^(-2t) + 2/5 t e^(3t) - 2/25 e^(3t)"), out DelayedImage? image));
        Assert.Equal(Task("2/((s+2)(s-3)^2)").Function, image.Function);
    }

    [Fact]
    public void ADelay_IsShiftedInTime()
    {
        Assert.Equal("f (t) = e^(-(t - 2))*1(t - 2)", TextFormatter.Format(Explain("F(s) = e^(-2s)/(s+1)").Result!));
    }

    [Theory]
    [InlineData("(s^2+4*s+13)^(-1)")]
    [InlineData("1/(s^3+s+1)")]
    [InlineData("(s+4)/(s^2+4*s+13)")]
    public void OtherFunctions_GetASolution(string text) => Assert.NotEmpty(Explain(text).Steps);
}
