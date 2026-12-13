using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Generator;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>The „Ćwiczenia” window without showing it: a new task, the verdicts, the score and the key.</summary>
public sealed class PracticeFormTests
{
    private static string AnswerOf(PracticeForm window) =>
        TextFormatter.Format(DisplayBuilder.FromRational(window.Session.Current!.Answer));

    [Fact]
    public void BeforeTheFirstTask_CheckingAndTheKeyAskForATask()
    {
        using var window = new PracticeForm(Theme.Light);

        Assert.Null(window.CheckAnswer());
        Assert.Contains("Nowe zadanie", window.Verdict, StringComparison.Ordinal);
        window.ShowKey();
        Assert.Contains("Nowe zadanie", window.Verdict, StringComparison.Ordinal);
        Assert.Equal("Poprawne: 0 z 0", window.Score);
        Assert.Null(window.Picture);
    }

    [Theory]
    [InlineData(ProblemLevel.Easy)]
    [InlineData(ProblemLevel.Medium)]
    [InlineData(ProblemLevel.Hard)]
    public void ANewTask_ShowsTheDiagram_AtTheChosenLevel(ProblemLevel level)
    {
        using var window = new PracticeForm(Theme.Light, startSeed: 3) { Level = level };

        window.NewProblem();

        Assert.NotNull(window.Picture);
        Assert.True(window.Picture!.ReadOnly);
        Assert.Equal(level, window.Session.Current!.Level);
        Assert.Equal("Poprawne: 0 z 1", window.Score);
    }

    [Fact]
    public void ACorrectAnswer_RaisesTheScore()
    {
        using var window = new PracticeForm(Theme.Light, startSeed: 4);
        window.NewProblem();

        window.Answer = AnswerOf(window);
        AnswerCheck? check = window.CheckAnswer();

        Assert.True(check!.IsCorrect);
        Assert.Equal("Poprawne: 1 z 1", window.Score);
        Assert.Contains("Dobrze", window.Verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongOrUnreadableAnswer_GivesAPolishMessage_AndNoPoint()
    {
        using var window = new PracticeForm(Theme.Light, startSeed: 5);
        window.NewProblem();

        window.Answer = "G1";
        Assert.False(window.CheckAnswer()!.IsCorrect);
        string wrong = window.Verdict;
        window.Answer = "((";
        Assert.Equal(AnswerVerdict.Unreadable, window.CheckAnswer()!.Verdict);

        Assert.False(string.IsNullOrWhiteSpace(wrong));
        Assert.False(string.IsNullOrWhiteSpace(window.Verdict));
        Assert.DoesNotContain("null", window.Verdict, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Poprawne: 0 z 1", window.Score);
    }

    [Fact]
    public void TheKey_ShowsTheSteps_AndTheTaskNoLongerScores()
    {
        using var window = new PracticeForm(Theme.Light, startSeed: 6);
        window.NewProblem();

        window.ShowKey();
        window.Answer = AnswerOf(window);
        window.CheckAnswer();

        Assert.NotEmpty(window.Texts);
        Assert.Contains("punkt nie liczy się", window.Verdict, StringComparison.Ordinal);
        Assert.Equal("Poprawne: 0 z 1", window.Score);
    }

    [Fact]
    public void ANewTask_ClearsTheAnswer_AndTheKey()
    {
        using var window = new PracticeForm(Theme.Light, startSeed: 7);
        window.NewProblem();
        window.ShowKey();
        window.Answer = "abc";

        window.NewProblem();

        Assert.Equal(string.Empty, window.Answer);
        Assert.Empty(window.Texts);
        Assert.Equal(string.Empty, window.Verdict);
    }
}
