using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>A whole set split into tasks (LWE-009): numbers, headings, remarks, ellipses, empty lines and the ranges in the text.</summary>
public sealed class TaskSetParserTests
{
    private const string Set1 = """
        Zestaw 1 (transformata Laplace’a)
        Znaleźć oryginał:
        1. F(s) = 2/(s^2(3s+1))
        2. Y(s) = 2/((s+2)(s-3)^2)   (metodą residuów)
        Rozwiązać równania różniczkowe (metodą operatorową):
        3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2
        4) 3x' + e^(-t) + x = 4 … (1), x(0+) = 1
        Zad. 5 v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        Zadanie 6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        """;

    [Fact]
    public void TheSetOfTheSheet_GivesSixTasksOfTheRightKinds()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(Set1);

        Assert.Equal([1, 2, 3, 4, 5, 6], tasks.Select(task => task.Number));
        Assert.Equal(
            [LaplaceTaskKind.Inverse, LaplaceTaskKind.Inverse, LaplaceTaskKind.DifferentialEquation, LaplaceTaskKind.DifferentialEquation, LaplaceTaskKind.DifferentialEquation, LaplaceTaskKind.DifferentialEquation],
            tasks.Select(task => task.Classification.Kind!.Value));
        Assert.Equal("Znaleźć oryginał", tasks[0].Heading);
        Assert.Equal("Rozwiązać równania różniczkowe (metodą operatorową)", tasks[5].Heading);
    }

    [Fact]
    public void RemarksAndEllipses_AreLeftOut()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(Set1);

        Assert.Equal("Y(s) = 2/((s+2)(s-3)^2)", tasks[1].Text);
        Assert.Equal("3x' + e^(-t) + x = 4 , x(0+) = 1", tasks[3].Text);
    }

    [Fact]
    public void TheRange_PointsAtTheTaskInTheText()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(Set1);

        Assert.Equal("F(s) = 2/(s^2(3s+1))", Set1.Substring(tasks[0].Start, tasks[0].Length));
        Assert.Equal("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", Set1.Substring(tasks[4].Start, tasks[4].Length));
    }

    [Fact]
    public void EmptyLines_BetweenTasks_AreSkipped()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split("\n\n1. F(s) = 1/(s+1)\n\n\n2. f(t) = 3te^(-2t)\n\n");

        Assert.Equal(2, tasks.Count);
        Assert.Equal(LaplaceTaskKind.Inverse, tasks[0].Classification.Kind);
        Assert.Equal(LaplaceTaskKind.Forward, tasks[1].Classification.Kind);
    }

    [Fact]
    public void WindowsLineEnds_WorkTheSame()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(Set1.Replace("\r\n", "\n").Replace("\n", "\r\n"));

        Assert.Equal(6, tasks.Count);
        Assert.Equal("F(s) = 2/(s^2(3s+1))", tasks[0].Text);
    }

    [Fact]
    public void TheEquationsOfASystem_InTheNextLines_AreOneTask()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split("Rozwiązać układ równań:\n1. x' = -x + y\ny' = -y\nx(0) = 1, y(0) = 0\n\n2. v' + v = 0, v(0) = 1");

        Assert.Equal(2, tasks.Count);
        Assert.Equal("x' = -x + y\ny' = -y\nx(0) = 1, y(0) = 0", tasks[0].Text);
        Assert.Equal(LaplaceTaskKind.EquationSystem, tasks[0].Classification.Kind);
        Assert.Equal(LaplaceTaskKind.DifferentialEquation, tasks[1].Classification.Kind);
    }

    [Fact]
    public void TheHeading_DecidesAnAmbiguousTask()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split("Znaleźć transformatę:\n1) 5\nZnaleźć oryginał:\n2) 5\n3) 7");

        Assert.Equal([LaplaceTaskKind.Forward, LaplaceTaskKind.Inverse, LaplaceTaskKind.Inverse], tasks.Select(task => task.Classification.Kind!.Value));
    }

    [Fact]
    public void ANumberOnItsOwnLine_TakesTheNextLine()
    {
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split("1.\nF(s) = 1/s");

        Assert.Equal("F(s) = 1/s", Assert.Single(tasks).Text);
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t)")]
    [InlineData("3.5x' + x = 0")]
    [InlineData("Zestaw 1")]
    public void ALineWithoutATaskNumber_StartsNoTask(string text) =>
        Assert.Empty(TaskSetParser.Split(text));

    [Theory]
    [InlineData("sinh(2t) (wskazówka: tablica)", "sinh(2t)")]
    [InlineData("e^(-t)cos(3t)", "e^(-t)cos(3t)")]
    [InlineData("x' + x = delta(t) ... (2)", "x' + x = delta(t)")]
    [InlineData("y(0+) = 1 (warunek)", "y(0+) = 1")]
    public void Clean_LeavesOutOnlyRemarks(string text, string clean) =>
        Assert.Equal(clean, TaskSetParser.Clean(text));
}
