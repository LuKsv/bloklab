using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Generator;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Mistakes;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The practice mode of the Laplace section (LDZ-022): checking the typed result, the diagnosis and the counter.</summary>
public sealed class LaplacePracticeSessionTests
{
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
        return new GeneratedLaplaceTask(0, LaplaceTaskLevel.Medium, GeneratedTaskKind.Original, text, original);
    }

    [Theory]
    [InlineData("2e^(-2t)·(1 + 4t)")]
    [InlineData("v(t) = 2e^(-2t) + 8t·e^(-2t)")]
    [InlineData("8t·e^(-2t) + 2·e^(-2t)·1(t)")]
    public void ACorrectResult_InAnotherEquivalentForm_IsAccepted(string answer)
    {
        LaplaceAnswerCheck check = LaplacePracticeSession.Check(Equation("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4"), answer);

        Assert.True(check.IsCorrect, check.Message);
        Assert.Empty(check.Mistakes);
    }

    [Theory]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "2e^(-2t) + 4t·e^(-2t)", MistakeKind.LostCondition)]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "e^(2t)·cos(3t) + 2/3·e^(2t)·sin(3t)", MistakeKind.PoleSign)]
    [InlineData("F(s) = 1/(s+1)^3", "t^2·e^(-t)", MistakeKind.MissingFactorial)]
    public void ThreeTypicalMistakes_GiveTheRightDiagnosis(string task, string answer, MistakeKind kind)
    {
        GeneratedLaplaceTask generated = task.StartsWith("F(s)", StringComparison.Ordinal) ? Original(task) : Equation(task);

        LaplaceAnswerCheck check = LaplacePracticeSession.Check(generated, answer);

        Assert.Equal(LaplaceAnswerVerdict.Wrong, check.Verdict);
        Assert.Equal(kind, Assert.Single(check.Mistakes).Kind);
        Assert.Equal(check.Mistakes[0].Description, check.Message);
    }

    [Fact]
    public void AnUnknownWrongResult_GetsAGeneralHint()
    {
        LaplaceAnswerCheck check = LaplacePracticeSession.Check(Original("F(s) = 1/(s+1)^3"), "5e^(-7t)");

        Assert.Equal(LaplaceAnswerVerdict.Wrong, check.Verdict);
        Assert.Empty(check.Mistakes);
        Assert.Contains("krok po kroku", check.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("e^(-2t")]
    [InlineData("??")]
    public void AnUnreadableResult_GetsAPolishMessage(string answer)
    {
        LaplaceAnswerCheck check = LaplacePracticeSession.Check(Original("F(s) = 1/(s+1)^3"), answer);

        Assert.Equal(LaplaceAnswerVerdict.Unreadable, check.Verdict);
        Assert.Contains("f(t) =", check.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("null", check.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exception", check.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void TheAnswerOfAGeneratedTask_AsText_IsAccepted(LaplaceTaskLevel level)
    {
        var session = new LaplacePracticeSession(level, 7);
        for (int i = 0; i < 40; i++)
        {
            GeneratedLaplaceTask task = session.NewTask();
            // As the program writes it, also folded: e^(−(t − 2))·(cos 3(t − 2) − 2 sin 3(t − 2))·1(t − 2).
            string answer = task.Answer.ToString();
            LaplaceAnswerCheck check = session.Submit("f(t) = " + answer);
            Assert.True(check.IsCorrect, $"{task.Text}: {answer}: {check.Message}");
        }

        Assert.Equal(40, session.Correct);
    }

    [Theory]
    [InlineData("e^(-(t-2))·cos(3(t-2))·1(t-2) - 2e^(-(t-2))·sin(3(t-2))·1(t-2)")]
    [InlineData("e^(-(t-2))·(cos(3(t-2)) - 2sin(3(t-2)))·1(t-2)")]
    public void AShiftedProduct_WithTheSameArgument_IsRead(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        Assert.Equal(2, function.Terms.Length);
        Assert.All(function.Terms, term => Assert.Equal(2, term.Delay));
        Assert.False(TimeExprParser.TryParse("e^(-(t-2))·cos(3(t-2))", out _, out _));
    }

    [Fact]
    public void TheSession_AlternatesOriginalsAndEquations_AndRepeatsWithTheSameSeed()
    {
        var first = new LaplacePracticeSession(LaplaceTaskLevel.Easy, 3);
        var second = new LaplacePracticeSession(LaplaceTaskLevel.Easy, 3);

        GeneratedLaplaceTask[] tasks = [first.NewTask(), first.NewTask(), first.NewTask()];

        Assert.Equal([GeneratedTaskKind.Original, GeneratedTaskKind.Equation, GeneratedTaskKind.Original], tasks.Select(task => task.Kind));
        Assert.Equal(tasks.Select(task => task.Text), [second.NewTask().Text, second.NewTask().Text, second.NewTask().Text]);
    }

    [Fact]
    public void ATask_CountsOnce_AndNotAfterTheSolutionWasShown()
    {
        var session = new LaplacePracticeSession(LaplaceTaskLevel.Easy, 1);
        GeneratedLaplaceTask task = session.NewTask();

        Assert.False(session.Submit("0").IsCorrect);
        Assert.True(session.Submit(task.Answer.ToString()).IsCorrect);
        Assert.True(session.Submit(task.Answer.ToString()).IsCorrect);
        Assert.Equal(1, session.Correct);

        GeneratedLaplaceTask next = session.NewTask();
        Assert.Same(next, session.ShowSolution());
        Assert.True(session.Submit(next.Answer.ToString()).IsCorrect);
        Assert.Equal(1, session.Correct);
        Assert.Equal(2, session.Asked);
    }

    [Fact]
    public void Submitting_BeforeTheFirstTask_IsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => new LaplacePracticeSession().Submit("e^(-t)"));
    }
}
