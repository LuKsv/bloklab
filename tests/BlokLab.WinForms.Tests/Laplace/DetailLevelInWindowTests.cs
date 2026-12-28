using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The level of detail of the steps (LDZ-020): „Krótko”, „Jak na zajęciach”, „Bardzo szczegółowo” in the status bar; more
/// steps with each level, the same result, remembered in the settings, used by the PDF.
/// </summary>
public sealed class DetailLevelInWindowTests
{
    private const string Task = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";

    private static (int Steps, string Result) SolvedAt(DetailLevel level, string task = Task)
    {
        using var form = new LaplaceForm(Theme.Light) { Detail = level };
        form.EquationText = task;
        Assert.True(form.Solve(), form.Problem);
        return (form.LastSolution!.Solution.Steps.Length, TextFormatter.Format(form.LastSolution.Solution.Result));
    }

    [Fact]
    public void TheSteps_GrowWithTheLevel_AndTheResultStaysTheSame()
    {
        (int brief, string briefResult) = SolvedAt(DetailLevel.Brief);
        (int normal, string normalResult) = SolvedAt(DetailLevel.Normal);
        (int detailed, string detailedResult) = SolvedAt(DetailLevel.Detailed);

        Assert.True(brief <= normal && normal < detailed, $"{brief} <= {normal} < {detailed}");
        Assert.Equal(normalResult, briefResult);
        Assert.Equal(normalResult, detailedResult);
    }

    [Fact]
    public void TheBriefLevel_LeavesOutTheChecks_OfAnOriginal_AndKeepsTheResult()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = "F(s) = 2/(s^2(3s+1))";
        Assert.True(form.Solve(), form.Problem);
        Solution normal = form.LastOriginal!;

        form.Detail = DetailLevel.Brief;
        Solution brief = form.LastOriginal!;

        Assert.True(brief.Steps.Length < normal.Steps.Length, $"{brief.Steps.Length} < {normal.Steps.Length}");
        Assert.DoesNotContain(brief.Steps, step => step.Kind == StepKind.Check);
        Assert.Equal(TextFormatter.Format(normal.Result), TextFormatter.Format(brief.Result));
    }

    [Fact]
    public void TheDefault_IsAsOnTheClasses_AndTheSwitchSaysSo()
    {
        using var form = new LaplaceForm(Theme.Light);

        Assert.Equal(DetailLevel.Normal, form.Detail);
        Assert.Equal("Kroki: " + Ui.LaplaceDetailNormal, form.DetailSwitch.Text);
        Assert.Equal([false, true, false], form.DetailSwitch.DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Checked));
    }

    [Fact]
    public void ClickingALevel_SolvesTheShownTaskAgain()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = Task;
        Assert.True(form.Solve());
        int normal = form.LastSolution!.Solution.Steps.Length;

        form.DetailSwitch.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.LaplaceDetailDetailed).PerformClick();

        Assert.Equal(DetailLevel.Detailed, form.Detail);
        Assert.True(form.LastSolution!.Solution.Steps.Length > normal);
        Assert.Equal("Kroki: " + Ui.LaplaceDetailDetailed, form.DetailSwitch.Text);
    }

    [Fact]
    public void TheLevel_IsSavedWithTheWindowSettings()
    {
        string folder = Directory.CreateTempSubdirectory("bloklab-detail-").FullName;
        try
        {
            var store = new LaplaceWindowSettingsStore(Path.Combine(folder, "laplace.json"));
            using (var form = new LaplaceForm(Theme.Light) { Detail = DetailLevel.Brief })
            {
                Assert.True(store.Save(form.CurrentSettings()));
            }

            Assert.Equal(DetailLevel.Brief, store.Load()!.Detail);
            using var next = new LaplaceForm(Theme.Light);
            next.Restore(store.Load()!);
            Assert.Equal(DetailLevel.Brief, next.Detail);

            File.WriteAllText(store.Path, """{"Left":1,"Top":2,"Width":1100,"Height":700,"Maximized":false,"LeftShare":500}""");
            Assert.Equal(DetailLevel.Normal, store.Load()!.Detail);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void ThePdf_UsesTheChosenLevel()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = Task;

        form.Detail = DetailLevel.Brief;
        int brief = form.SolvedTasks()[0].Solution!.Steps.Length;
        form.Detail = DetailLevel.Detailed;
        int detailed = form.SolvedTasks()[0].Solution!.Steps.Length;

        Assert.True(brief < detailed, $"{brief} < {detailed}");
    }
}
