using BlokLab.Engine.Laplace;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// A whole set of tasks pasted into the window (LDZ-015): the tasks and their kinds in a list on the left, „Rozwiąż
/// wszystkie”, the state of every task and moving between the tasks with the list.
/// </summary>
public sealed class TaskSetInWindowTests
{
    // Set 1 of the user's sheet (docs/STYL.md §4), as in TaskSetParserTests.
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
    public void TheSet_GivesSixTasks_TwoOriginalsAndFourEquations_AllSolved()
    {
        using var form = new LaplaceForm(Theme.Light);

        Assert.True(form.LoadSet(Set1));
        int solved = form.SolveAll();

        Assert.Equal(6, form.SetTasks.Count);
        Assert.Equal(2, form.SetTasks.Count(t => t.Classification.Kind == LaplaceTaskKind.Inverse));
        Assert.Equal(4, form.SetTasks.Count(t => t.Classification.Kind == LaplaceTaskKind.DifferentialEquation));
        Assert.Equal(6, solved);
        Assert.All(form.SetStates, state => Assert.True(state));
        Assert.Equal(6, form.SetList.Items.Count);
        Assert.All(form.SetList.Items.Cast<string>(), item => Assert.EndsWith(Ui.LaplaceSetSolved, item, StringComparison.Ordinal));
        Assert.StartsWith("1. " + Ui.LaplaceKindInverse, (string)form.SetList.Items[0], StringComparison.Ordinal);
        Assert.StartsWith("3. " + Ui.LaplaceKindEquation, (string)form.SetList.Items[2], StringComparison.Ordinal);
    }

    [Fact]
    public void SelectingATask_OpensIt()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));

        form.SetList.SelectedIndex = 5;

        Assert.NotNull(form.LastSolution);
        Assert.Equal("y", form.LastSolution!.Solution.Result is Algebra.Display.MathNode.Equation { Sides: [Algebra.Display.MathNode.Evaluated { Expression: Algebra.Display.MathNode.Symbol { Letter: var letter } }, ..] } ? letter : null);
        Assert.True(form.SetStates[5]);

        form.SetList.SelectedIndex = 0;

        Assert.NotNull(form.LastOriginal);
    }

    [Fact]
    public void AWrongTask_IsMarkedAsAnError()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet("1. F(s) = 1/(s+1)\n2. x' + = 3"));

        form.SolveAll();

        Assert.Equal([true, false], form.SetStates);
        Assert.EndsWith(Ui.LaplaceSetError, (string)form.SetList.Items[1], StringComparison.Ordinal);
    }

    [Fact]
    public void OneTask_IsNotASet()
    {
        using var form = new LaplaceForm(Theme.Light);

        Assert.False(form.LoadSet("1. F(s) = 1/(s+1)"));
        Assert.Empty(form.SetTasks);
    }
}
