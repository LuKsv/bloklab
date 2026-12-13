using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Generator;

namespace BlokLab.Engine.Tests.Diagrams.Generator;

public class PracticeSessionTests
{
    private static string AnswerText(GeneratedProblem problem) => TextFormatter.Format(DisplayBuilder.FromRational(problem.Answer));

    [Fact]
    public void BeforeTheFirstTask_NothingCanBeSubmitted()
    {
        PracticeSession session = new();

        Assert.Null(session.Current);
        Assert.Contains("nowe zadanie", Assert.Throws<InvalidOperationException>(() => session.Submit("G1")).Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(session.ShowKey);
    }

    [Fact]
    public void ACorrectAnswer_CountsOnce()
    {
        PracticeSession session = new(ProblemLevel.Easy, 10);
        GeneratedProblem problem = session.NewProblem();

        AnswerCheck first = session.Submit(AnswerText(problem));
        AnswerCheck again = session.Submit(AnswerText(problem));

        Assert.True(first.IsCorrect, AnswerText(problem));
        Assert.True(again.IsCorrect);
        Assert.Equal((1, 1, 0, true), (session.Asked, session.Correct, session.Mistakes, session.IsSolved));
    }

    [Fact]
    public void WrongAnswers_AreCountedAsMistakes_AndDoNotScore()
    {
        PracticeSession session = new(ProblemLevel.Easy, 11);
        session.NewProblem();

        AnswerCheck wrong = session.Submit("G1");
        AnswerCheck unreadable = session.Submit("((");

        Assert.False(wrong.IsCorrect);
        Assert.Equal(AnswerVerdict.Unreadable, unreadable.Verdict);
        Assert.Equal((0, 2, false), (session.Correct, session.Mistakes, session.IsSolved));
    }

    [Fact]
    public void LookingAtTheKey_MeansTheTaskDoesNotScore()
    {
        PracticeSession session = new(ProblemLevel.Medium, 12);
        GeneratedProblem problem = session.NewProblem();

        GeneratedProblem key = session.ShowKey();
        session.Submit(AnswerText(problem));

        Assert.Same(problem, key);
        Assert.Equal((1, 0, true), (session.Asked, session.Correct, session.KeyShown));
    }

    [Fact]
    public void ANewTask_ResetsTheTaskCounters_AndKeepsTheScore()
    {
        PracticeSession session = new(ProblemLevel.Easy, 13);
        GeneratedProblem first = session.NewProblem();
        session.Submit(AnswerText(first));
        session.Submit("G1");

        GeneratedProblem second = session.NewProblem();

        Assert.NotEqual(first.Seed, second.Seed);
        Assert.Equal((2, 1, 0, false, false), (session.Asked, session.Correct, session.Mistakes, session.IsSolved, session.KeyShown));
    }

    [Fact]
    public void TheLevel_CanChangeBetweenTasks_AndTheSequenceIsRepeatable()
    {
        PracticeSession a = new(ProblemLevel.Easy, 50);
        PracticeSession b = new(ProblemLevel.Easy, 50);
        a.NewProblem();
        b.NewProblem();
        a.Level = ProblemLevel.Hard;
        b.Level = ProblemLevel.Hard;

        GeneratedProblem fromA = a.NewProblem();
        GeneratedProblem fromB = b.NewProblem();

        Assert.Equal(ProblemLevel.Hard, fromA.Level);
        Assert.Equal(fromA.Answer, fromB.Answer);
        Assert.Equal(51, fromA.Seed);
    }
}
