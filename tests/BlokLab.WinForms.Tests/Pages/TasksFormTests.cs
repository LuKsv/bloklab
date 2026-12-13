using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>The „Zadania” window without showing it: tiles, examples, solving and Polish errors.</summary>
public sealed class TasksFormTests
{
    [Fact]
    public void Tiles_AreTheTypesOfTheRegistry()
    {
        using var window = new TasksForm(Theme.Light);

        string[] names = [.. window.Tiles.Select(tile => tile.Text)];

        Assert.Equal(TaskTypeRegistry.Default.Types.Select(type => type.Name).Order(), names.Order());
        Assert.Equal(TaskTypeRegistry.Default.Types.Length, names.Length);
    }

    [Fact]
    public void EveryTypeSolvesItsOwnExample()
    {
        foreach (ITaskType type in TaskTypeRegistry.Default.Types)
        {
            using var window = new TasksForm(Theme.Light);
            window.Select(type);

            Assert.True(window.Solve(), type.Id);
            Assert.Equal(type.Example.ReplaceLineEndings("\n").Trim(), window.Input.ReplaceLineEndings("\n").Trim());
            Assert.NotEmpty(window.LastResult!.Solutions);
            Assert.Contains(window.Texts, text => text.Length > 0);
        }
    }

    [Fact]
    public void StabilityExample_ShowsTheConditionOnK()
    {
        using var window = new TasksForm(Theme.Light);
        window.Select(TaskTypeRegistry.Default.Find("stabilnosc")!);

        Assert.True(window.Solve());

        Assert.Contains(window.Texts, text => text.Contains("0 < K < 6", StringComparison.Ordinal));
    }

    [Fact]
    public void SteadyStateExample_ShowsTheTypeAndTheRampError()
    {
        using var window = new TasksForm(Theme.Light);
        window.Select(TaskTypeRegistry.Default.Find("uchyb")!);

        Assert.True(window.Solve());

        Assert.Equal(2, window.LastResult!.Solutions.Length);
    }

    [Fact]
    public void ResponseExample_GivesStepImpulseAndRamp()
    {
        using var window = new TasksForm(Theme.Light);
        window.Select(TaskTypeRegistry.Default.Find("odpowiedz")!);

        Assert.True(window.Solve());

        Assert.Equal(3, window.LastResult!.Solutions.Length);
    }

    [Fact]
    public void WrongInput_IsListedInPolish()
    {
        using var window = new TasksForm(Theme.Light);
        window.Select(TaskTypeRegistry.Default.Find("uchyb")!);
        window.Input = "K/(s+1)";

        Assert.False(window.Solve());

        Assert.Contains(Ui.TasksErrorsTitle, window.Texts);
        Assert.Contains(window.Texts, text => text.Contains("bez parametrów", StringComparison.Ordinal));
    }

    [Fact]
    public void SelectingAnotherType_SwapsTheExample_ButKeepsOwnText()
    {
        using var window = new TasksForm(Theme.Light);
        ITaskType first = TaskTypeRegistry.Default.Find("uchyb")!;
        ITaskType second = TaskTypeRegistry.Default.Find("ulamki")!;
        window.Select(first);
        window.Select(second);
        Assert.Equal(second.Example, window.Input.ReplaceLineEndings("\n"));

        window.Input = "1/(s+7)";
        window.Select(first);

        Assert.Equal("1/(s+7)", window.Input);
    }

    [Fact]
    public void LastUsedType_IsFirstNextTime()
    {
        using (var window = new TasksForm(Theme.Light))
        {
            window.Select(TaskTypeRegistry.Default.Find("odpowiedz")!);
            window.Solve();
        }

        using var next = new TasksForm(Theme.Light);

        Assert.Equal("Odpowiedź czasowa", next.Tiles[0].Text);
        Assert.Equal("odpowiedz", next.SelectedType.Id);
    }

    [Fact]
    public void ViewMenu_HasTheTasksWindow()
    {
        using var form = new MainForm(() => false);
        ToolStripMenuItem view = form.MainMenuStrip!.Items.Cast<ToolStripItem>().OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuView);

        Assert.Contains(Ui.MenuTasks, view.DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text));
    }
}
