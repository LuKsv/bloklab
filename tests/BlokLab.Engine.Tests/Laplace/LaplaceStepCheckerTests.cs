using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Generator;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>„Sprawdź mój krok” (LDZ-023): X(s), the partial fractions and the completed square: right, a diagnosed mistake, unreadable.</summary>
public sealed class LaplaceStepCheckerTests
{
    private const string Critical = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";
    private const string Complex = "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0";

    private static GeneratedLaplaceTask Equation(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? ode, out _));
        Assert.True(OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _));
        return new GeneratedLaplaceTask(0, LaplaceTaskLevel.Medium, GeneratedTaskKind.Equation, text, TimeExpr.From(solution.Result));
    }

    private static GeneratedLaplaceTask Original(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out _));
        Assert.True(ResidueInverse.TrySolve(task.Function, out _, out _, out TimeExpr? original, out _));
        return new GeneratedLaplaceTask(0, LaplaceTaskLevel.Easy, GeneratedTaskKind.Original, text, original);
    }

    private static GeneratedLaplaceTask Task(string text) => text.StartsWith("F(s)", StringComparison.Ordinal) ? Original(text) : Equation(text);

    [Theory]
    [InlineData(Critical, LaplaceStepKind.Transform, "X(s) = (2s + 12)/(s + 2)^2")]
    [InlineData(Critical, LaplaceStepKind.Transform, "(2s + 12)/(s^2 + 4s + 4)")]
    [InlineData(Critical, LaplaceStepKind.Decomposition, "2/(s + 2) + 8/(s + 2)^2")]
    [InlineData(Critical, LaplaceStepKind.Decomposition, "8/(s + 2)^2 + 2/(s + 2)")]
    [InlineData("F(s) = 1/((s+1)(s+2))", LaplaceStepKind.Decomposition, "F(s) = 1/(s + 1) − 1/(s + 2)")]
    [InlineData(Complex, LaplaceStepKind.CompletedSquare, "(s + 2)/((s + 2)^2 + 9) + 2/((s + 2)^2 + 9)")]
    [InlineData("F(s) = (2s + 20)/((s^2 + 4)(s + 2))", LaplaceStepKind.CompletedSquare, "-2s/(s^2 + 4) + 6/(s^2 + 4) + 2/(s + 2)")]
    public void ARightStep_IsGood(string task, LaplaceStepKind kind, string typed)
    {
        LaplaceStepCheck check = LaplaceStepChecker.Check(Task(task), kind, typed);

        Assert.True(check.IsCorrect, check.Message);
        Assert.StartsWith("Dobrze", check.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Critical, LaplaceStepKind.Transform, "(2s + 8)/(s + 2)^2", "Zgubiony warunek")]
    [InlineData(Critical, LaplaceStepKind.Transform, "(5s + 1)/(s + 2)^2", "X(s) różni się")]
    [InlineData(Critical, LaplaceStepKind.Decomposition, "2/(s + 2) + 6/(s + 2)^2", "ma zły licznik")]
    [InlineData(Critical, LaplaceStepKind.Decomposition, "2/(s - 2) + 8/(s - 2)^2", "Zły znak bieguna")]
    [InlineData(Critical, LaplaceStepKind.Decomposition, "2/(s + 2)", "brakuje ułamka")]
    [InlineData("F(s) = 1/((s+1)(s+2))", LaplaceStepKind.Decomposition, "1/((s + 1)(s + 2))", "nie jest ułamkiem prostym")]
    [InlineData(Complex, LaplaceStepKind.CompletedSquare, "(s + 4)/(s^2 + 4s + 13)", "(s − σ)² + ω²")]
    [InlineData(Complex, LaplaceStepKind.CompletedSquare, "(s + 2)/((s + 2)^2 + 9) + 3/((s + 2)^2 + 9)", "ma zły licznik")]
    [InlineData("F(s) = 1/((s+1)(s+2))", LaplaceStepKind.Transform, "1/(s + 1)", "F(s) jest dane")]
    public void AWrongStep_GetsTheDifference_WithoutTheNextStep(string task, LaplaceStepKind kind, string typed, string expected)
    {
        LaplaceStepCheck check = LaplaceStepChecker.Check(Task(task), kind, typed);

        Assert.Equal(LaplaceAnswerVerdict.Wrong, check.Verdict);
        Assert.Contains(expected, check.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("8/(s + 2)", check.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("X(s) = (s + 1/(")]
    [InlineData("e^(-2s)/(s + 1)")]
    [InlineData("??")]
    public void AnUnreadableStep_GetsAPolishMessage(string typed)
    {
        LaplaceStepCheck check = LaplaceStepChecker.Check(Equation(Critical), LaplaceStepKind.Decomposition, typed);

        Assert.Equal(LaplaceAnswerVerdict.Unreadable, check.Verdict);
        Assert.Contains("Wpisz", check.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("null", check.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exception", check.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void TheTransformOfEveryGeneratedEquation_AsTheProgramWritesIt_IsGood(LaplaceTaskLevel level)
    {
        for (int seed = 1; seed < 60; seed += 2)
        {
            GeneratedLaplaceTask task = LaplaceTaskGenerator.Generate(seed, level, GeneratedTaskKind.Equation);
            Assert.True(OdeParser.TryParse(task.Text, out OdeTask? ode, out _));
            Assert.True(OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _));

            LaplaceStepCheck check = LaplaceStepChecker.Check(task, LaplaceStepKind.Transform, "X(s) = " + solution.Transform);

            Assert.True(check.IsCorrect, $"{task.Text}: {solution.Transform}: {check.Message}");
        }
    }
}
