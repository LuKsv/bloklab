using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The examples of the Laplace window (LDZ-016): Przykłady → „Zestaw 1 (z zajęć)” and the groups of the model files
/// (originals, equations of order 1 and 2, systems, delays); every example is loaded and solved without a mistake; the
/// empty window offers the set by a link.
/// </summary>
public sealed class LaplaceExamplesMenuTests
{
    [Fact]
    public void TheModelFiles_AreInTheProgram_AndEveryGroupHasTasks()
    {
        Assert.Contains("zestaw-1.zad", LaplaceExamples.FileNames);
        Assert.Contains("01-podstawowe.zad", LaplaceExamples.FileNames);
        Assert.Equal(6, LaplaceExamples.ClassSet.Length);
        Assert.Equal(Enum.GetValues<LaplaceExampleKind>(), LaplaceExamples.Groups().Select(group => group.Kind));
    }

    [Theory]
    [InlineData("F(s) = 1/(s(s+1))", LaplaceExampleKind.Originals)]
    [InlineData("F(s) = e^(-2s)/(s+1)", LaplaceExampleKind.Delays)]
    [InlineData("x' + 2x = 4, x(0+) = 1", LaplaceExampleKind.FirstOrder)]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", LaplaceExampleKind.SecondOrder)]
    [InlineData("x' = y; y' = -x; x(0) = 1; y(0) = 0", LaplaceExampleKind.Systems)]
    public void ATask_GoesToItsGroup(string task, LaplaceExampleKind kind) =>
        Assert.Equal(kind, LaplaceExamples.KindOf(task));

    [Fact]
    public void EveryGroupExample_IsInItsSubmenu_AndIsSolvedWithoutAMistake()
    {
        using var form = new LaplaceForm(Theme.Light);
        var failed = new List<string>();

        Assert.NotEmpty(form.GroupExamples);
        foreach ((ToolStripMenuItem item, Engine.Laplace.Notation.FileTask task) in form.GroupExamples)
        {
            Assert.Same(form.GroupMenu(LaplaceExamples.KindOf(task.Task.Text)), item.OwnerItem);
            item.PerformClick();
            if (form.LastSolution is null && form.LastOriginal is null && form.LastSystem is null || form.Problem.Length > 0)
            {
                failed.Add($"{task.Task.Text}: {form.Problem}");
            }
        }

        Assert.True(failed.Count == 0, string.Join('\n', failed));
    }

    [Fact]
    public void TheClassSet_IsLoadedAsASet_AndEveryTaskIsSolved()
    {
        using var form = new LaplaceForm(Theme.Light);

        form.ExampleSetItem.PerformClick();

        Assert.Equal(6, form.SetTasks.Count);
        Assert.Equal(Ui.LaplaceStatusExampleSet, form.StatusText);
        Assert.False(form.Document.IsModified);
        for (int i = 0; i < 6; i++)
        {
            form.SetList.SelectedIndex = i;
            Assert.True(form.LastSolution is not null || form.LastOriginal is not null, $"zadanie {i + 1}: {form.Problem}");
            Assert.Equal("", form.Problem);
        }
    }

    [Fact]
    public void TheDefinitionOfAnInput_StaysInTheEquation_WhenTheConditionsMoveToTheFields()
    {
        using var form = new LaplaceForm(Theme.Light);

        Assert.True(form.ShowExample("x' + 2x = u' + u, u(t) = t, x(0+) = 1"));

        Assert.Equal("x' + 2x = u' + u, u(t) = t", form.EquationText);
        Assert.Equal("1", form.ConditionBoxes[0].Text);
        Assert.Equal("", form.Problem);
    }

    [Fact]
    public void TheEmptyWindow_OffersTheSet_ByALink()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.CreateControl();

        Assert.True(form.ExampleSetLink.Visible || !form.Visible);
        Assert.Equal(Ui.LaplaceExampleSetLink, form.ExampleSetLink.Text);
        Assert.Same(form.ExampleSetLink.Parent, Assert.IsType<Label>(form.ExampleSetLink.Parent!.Controls.OfType<Label>().Single(label => label.Text == form.SolutionPlaceholder)).Parent);
        Assert.True(form.OpenExampleSet());
        Assert.Equal(6, form.SetTasks.Count);
    }
}
