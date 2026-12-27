using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The problems of typed tasks explained (LWE-010): 25 wrong notations, each with what is wrong (a fragment of the message),
/// where (the marked characters) and how to correct it (a fragment of the suggestion); never „parse error”.
/// </summary>
public sealed class TaskDiagnosticsTests
{
    private const string Linear = "Metoda Laplace’a działa dla równań liniowych o stałych współczynnikach";

    [Theory]
    [InlineData("x' + (x = 1", "(x = 1", "nie jest zamknięty", "x' + (x = 1)")]
    [InlineData("x' + x) = 0", ")", "nie ma pary", "usuń ten „)”")]
    [InlineData("F(s) = 1/(s+1", "(s+1", "nie jest zamknięty", "F(s) = 1/(s+1)")]
    [InlineData("x' + x = sinh(2t", "(2t", "nie jest zamknięty", "sinh(2t)")]
    [InlineData("x' + x = e-t", "e-t", "brakuje znaku potęgi", "Czy chodziło o e^(−t)?")]
    [InlineData("x' + x = 3e-2t", "e-2t", "brakuje znaku potęgi", "Czy chodziło o e^(−2t)?")]
    [InlineData("x' + x = tg(t)", "tg", "Nie znam funkcji „tg”", "sin(t)/cos(t)")]
    [InlineData("x*x' + x = 0", "x*x'", "mnożona przez niewiadomą", "3x' + 2x")]
    [InlineData("x x' = 1", "x x'", "mnożona przez niewiadomą", "liczby i stałe parametry")]
    [InlineData("x^2 + x' = 0", "x^2", "w potędze", "pierwszej potędze")]
    [InlineData("x'^2 + x = 0", "x'^2", "w potędze", "pierwszej potędze")]
    [InlineData("x' + sin x = 0", "sin x", "argumentem funkcji sin", "sin(3t)")]
    [InlineData("x' + sin(x) = 0", "sin(x)", "argumentem funkcji sin", "sin(3t)")]
    [InlineData("x' + cos(2x) = 1", "cos(2x)", "argumentem funkcji cos", "sin(3t)")]
    [InlineData("x' + x = e^x", "e^x", "w wykładniku", "e^(−2t)")]
    [InlineData("x' + 1/x = 0", "x", "dzielenie przez niewiadomą", "x/2")]
    [InlineData("x' + 1/(x+1) = 0", "(x+1)", "dzielenie przez niewiadomą", "x/2")]
    [InlineData("t*x' + x = 0", "t*x'", "zależy od czasu t", "zamiast t·x'")]
    [InlineData("t x' + x = 0", "t x'", "zależy od czasu t", "zamiast t·x'")]
    [InlineData("x' + e^(-t)x = 0", "e^(-t)x", "zależy od czasu t", "Współczynniki muszą być stałe")]
    [InlineData("x'' + y' = 0", "y", "jedna niewiadoma, a są dwie: x i y", "osobnej linii")]
    [InlineData("dx/dt + dy/dt = 1", "dy/dt", "jedna niewiadoma, a są dwie: x i y", "po średniku")]
    [InlineData("x' + x = 2#", "#", "Nieoczekiwany znak „#”", "Usuń ten znak")]
    [InlineData("x' + x = ln t", "ln", "nie ma w tablicy", "v'' + 4v' + 4v = 0")]
    [InlineData("x(t)' + x = 0", "'", "x'(t)", "Popraw zaznaczone miejsce")]
    public void AWrongNotation_IsExplained(string text, string marked, string what, string how)
    {
        TaskProblem? problem = TaskDiagnostics.Check(text);

        Assert.NotNull(problem);
        Assert.False(problem.IsWarning, text);
        Assert.Equal(marked, text.Substring(problem.Start, problem.Length));
        Assert.Contains(what, problem.Message, StringComparison.Ordinal);
        Assert.Contains(how, problem.Suggestion, StringComparison.Ordinal);
        Assert.DoesNotContain("parse", problem.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exception", problem.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("null", problem.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("x*x' + x = 0")]
    [InlineData("x' + sin(x) = 0")]
    [InlineData("t*x' + x = 0")]
    public void ANonlinearEquation_SaysWhatTheMethodNeeds(string text) =>
        Assert.StartsWith(Linear, TaskDiagnostics.Check(text)!.Message, StringComparison.Ordinal);

    [Fact]
    public void AMissingUnknownAtANumber_IsAWarning()
    {
        const string Text = "x''+4x'+4=0";
        TaskProblem? problem = TaskDiagnostics.Check(Text);

        Assert.NotNull(problem);
        Assert.True(problem.IsWarning);
        Assert.Equal("4", Text.Substring(problem.Start, problem.Length));
        Assert.Equal(8, problem.Start);
        Assert.Contains("Czy chodziło o 4x?", problem.Suggestion, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownFunctionReadAsLetters_IsAWarning()
    {
        TaskProblem? problem = TaskDiagnostics.Check("x' + x = ctg(2t)");

        Assert.NotNull(problem);
        Assert.True(problem.IsWarning);
        Assert.Contains("„ctg”", problem.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    [InlineData("x' + x + 4 = 0")]
    [InlineData("x' + x = sin(3t)")]
    [InlineData("v'' + v = 0, dv(0+)/dt = 4")]
    [InlineData("F(s) = 2/(s^2(3s+1))")]
    [InlineData("f(t) = 3te^(-2t)")]
    public void ACorrectTask_HasNoProblem(string text) =>
        Assert.Null(TaskDiagnostics.Check(text));

    [Fact]
    public void AnEmptyField_AsksForATask()
    {
        TaskProblem? problem = TaskDiagnostics.Check("  ");

        Assert.NotNull(problem);
        Assert.Contains("puste", problem.Message, StringComparison.Ordinal);
    }
}
