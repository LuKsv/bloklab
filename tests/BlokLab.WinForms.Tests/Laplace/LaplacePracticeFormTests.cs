using BlokLab.Engine.Laplace.Generator;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// Zadanie → Ćwiczenia in the Laplace window (LDZ-022): a task from the generator, „Sprawdź” accepts an equivalent form and
/// names a typical mistake, „Pokaż rozwiązanie” solves the task in the section window, and the counter of the session.
/// </summary>
public sealed class LaplacePracticeFormTests
{
    [Fact]
    public void TheMenu_OpensThePracticeWindow_WithTheFirstTask()
    {
        using var form = new LaplaceForm(Theme.Light);

        form.PracticeItem.PerformClick();

        using LaplacePracticeForm practice = Assert.IsType<LaplacePracticeForm>(form.Practice);
        Assert.Equal(Ui.LaplaceMenuPractice, form.PracticeItem.Text);
        Assert.StartsWith("F(s) = ", practice.TaskText, StringComparison.Ordinal);
        Assert.Equal(Ui.LaplacePracticeAnswerOriginal, practice.AnswerCaption);
        Assert.Equal(string.Format(Ui.LaplacePracticeScore, 0, 1), practice.Score);
        Assert.Same(practice, form.OpenPractice());
    }

    [Fact]
    public void ACorrectAnswer_InAnotherForm_IsAccepted_AndCounted()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);
        practice.NewTask();
        GeneratedLaplaceTask task = Assert.IsType<GeneratedLaplaceTask>(practice.Session.Current);

        // The terms written in the reverse order: the same function.
        practice.Answer = string.Join(" + ", task.Answer.Terms.Reverse().Select(term => Engine.Laplace.Time.TimeExpr.Of(term).ToString()));
        practice.CheckAnswer();

        Assert.StartsWith("Dobrze", practice.Verdict, StringComparison.Ordinal);
        Assert.Equal(string.Format(Ui.LaplacePracticeScore, 1, 1), practice.Score);
    }

    [Fact]
    public void AWrongAnswer_GetsAMessage_AndAnUnreadableOneAPolishHint()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);
        practice.NewTask();

        practice.Answer = "7e^(-9t)";
        practice.CheckAnswer();
        Assert.Contains("różni się", practice.Verdict, StringComparison.Ordinal);

        practice.Answer = "e^(-2t";
        practice.CheckAnswer();
        Assert.StartsWith("Nie rozumiem wyniku", practice.Verdict, StringComparison.Ordinal);
        Assert.Equal(string.Format(Ui.LaplacePracticeScore, 0, 1), practice.Score);
    }

    [Fact]
    public void TheSecondTask_IsAnEquation_WithItsCaption()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);
        practice.NewTask();
        practice.NewTask();

        Assert.Equal(GeneratedTaskKind.Equation, practice.Session.Current?.Kind);
        Assert.Equal(Ui.LaplacePracticeAnswerEquation, practice.AnswerCaption);
        Assert.Contains("x(0+)", practice.TaskText, StringComparison.Ordinal);
    }

    [Fact]
    public void ShowSolution_SolvesTheTaskInTheSectionWindow_AndTheTaskDoesNotScore()
    {
        using var form = new LaplaceForm(Theme.Light);
        using LaplacePracticeForm practice = form.OpenPractice();
        GeneratedLaplaceTask task = Assert.IsType<GeneratedLaplaceTask>(practice.Session.Current);

        practice.ShowSolution();

        Assert.True(form.LastOriginal is not null, form.Problem);
        Assert.Empty(form.Problem);
        practice.Answer = task.Answer.ToString();
        practice.CheckAnswer();
        Assert.EndsWith(Ui.LaplacePracticeSolutionShown, practice.Verdict, StringComparison.Ordinal);
        Assert.Equal(string.Format(Ui.LaplacePracticeScore, 0, 1), practice.Score);
    }

    [Fact]
    public void TheLevel_ChangesTheNextTasks()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);

        practice.Level = LaplaceTaskLevel.Hard;
        practice.NewTask();

        Assert.Equal(LaplaceTaskLevel.Hard, practice.Session.Current?.Level);
    }

    [Fact]
    public void TheButtons_HaveTheirCaptions_AndEnterChecks()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);

        Assert.Equal(Ui.LaplacePracticeNew, practice.NewButton.Text);
        Assert.Equal(Ui.LaplacePracticeCheck, practice.CheckButton.Text);
        Assert.Equal(Ui.LaplacePracticeSolution, practice.SolutionButton.Text);
        Assert.Same(practice.CheckButton, practice.AcceptButton);
    }

    [Fact]
    public void Checking_WithoutATask_Says_WhatToDo()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);

        practice.CheckAnswer();

        Assert.Equal(Ui.LaplacePracticeNoTask, practice.Verdict);
    }

    [Fact]
    public void CheckStep_SaysGood_OrNamesTheDifference_OrAsksForAReadableStep()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);
        practice.NewTask();
        practice.NewTask();
        Assert.Equal(LaplaceStepKind.Transform, practice.StepKind);
        Assert.True(Engine.Laplace.Equations.OdeParser.TryParse(practice.TaskText, out var ode, out _));
        Assert.True(Engine.Laplace.Equations.OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out var solution, out _));

        practice.Step = "X(s) = " + solution.Transform;
        practice.CheckStep();
        Assert.StartsWith("Dobrze", practice.StepVerdict, StringComparison.Ordinal);

        practice.Step = "X(s) = 1/(s + 17)";
        practice.CheckStep();
        Assert.Contains("X(s) różni się", practice.StepVerdict, StringComparison.Ordinal);

        practice.Step = "X(s) = (s + 1/(";
        practice.CheckStep();
        Assert.StartsWith("Nie rozumiem zapisu kroku", practice.StepVerdict, StringComparison.Ordinal);
        Assert.Equal(Ui.LaplacePracticeCheckStep, practice.CheckStepButton.Text);
    }

    [Fact]
    public void AnOriginalTask_StartsWithTheDecomposition()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);

        practice.NewTask();

        Assert.Equal(LaplaceStepKind.Decomposition, practice.StepKind);
    }

    [Fact]
    public void Hint_GoesThroughThreeLevels_AndStartsAgainWithANewTask()
    {
        using var practice = new LaplacePracticeForm(Theme.Light);
        practice.NewTask();
        GeneratedLaplaceTask task = Assert.IsType<GeneratedLaplaceTask>(practice.Session.Current);

        var shown = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            practice.ShowHint();
            shown.Add(practice.Hint);
        }

        Assert.Equal(string.Format(Ui.LaplacePracticeHintText, 1, 3, LaplaceHints.For(task, 1)), shown[0]);
        Assert.StartsWith("Podpowiedź 3 z 3", shown[2], StringComparison.Ordinal);
        Assert.Equal(shown[2], shown[3]);
        Assert.All(shown, hint => Assert.DoesNotContain(task.Answer.ToString(), hint, StringComparison.Ordinal));
        Assert.Equal(Ui.LaplacePracticeHint, practice.HintButton.Text);

        practice.NewTask();
        Assert.Empty(practice.Hint);
        practice.ShowHint();
        Assert.StartsWith("Podpowiedź 1 z 3", practice.Hint, StringComparison.Ordinal);
    }
}
