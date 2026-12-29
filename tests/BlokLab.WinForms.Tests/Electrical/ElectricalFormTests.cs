using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The window of the section „Układy elektryczne”: a circuit in the text notation in, the solution step by step out.</summary>
public class ElectricalFormTests
{
    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Descendants(child)));

    private static SectionRegistry Sections() => SectionRegistry.Default(() => new Form(), () => new Form(), () => new ElectricalForm(Theme.Light));

    [Fact]
    public void TheElectricalCard_OpensTheWindow_AndIsSecond()
    {
        SectionRegistry sections = Sections();

        using Form? window = sections.Open("electrical");

        Assert.IsType<ElectricalForm>(window);
        Assert.True(sections.Find(StartSection.Electrical)!.IsAvailable);
        Assert.Equal(StartSection.Electrical, sections.All[1].Kind);
    }

    [Fact]
    public void OnTheStartScreen_Digit2_ChoosesTheElectricalSection()
    {
        using StartForm start = new(Theme.Light, Sections());
        start.Show();

        Assert.True(start.HandleKey(Keys.D2));

        Assert.Equal(StartSection.Electrical, start.Chosen);
    }

    [Fact]
    public void TheTextOfTheCircuit_IsHidden_AndTheViewMenuShowsIt()
    {
        using ElectricalForm form = new(Theme.Light);
        form.Show();
        Assert.False(form.ScriptVisible);
        Assert.False(form.ScriptBox.Visible);

        form.ScriptVisible = true;
        Assert.True(form.ScriptBox.Visible);
        Assert.Equal(DockStyle.Top, form.Canvas.Dock);
        Assert.True(form.Canvas.Height > 0);

        form.ScriptVisible = false;
        Assert.False(form.ScriptBox.Visible);
        Assert.Equal(DockStyle.Fill, form.Canvas.Dock);
        form.Close();
    }

    [Fact]
    public void TheWindow_IsTheCommonFrame()
    {
        using ElectricalForm form = new(Theme.Light);

        Assert.IsAssignableFrom<SectionShell>(form);
        Assert.Equal([Ui.MenuFile, Ui.MenuEdit, Ui.MenuView, Ui.MenuExamples], form.MenuBar.Items.Cast<ToolStripItem>().Select(item => item.Text));
        Assert.Same(form.ScriptBox.Parent, form.ContentArea);
        Assert.False(form.ScriptBox.Visible);
        Assert.Equal(DockStyle.Fill, form.Canvas.Dock);
        Assert.True(form.ToolSplit.Panel1Collapsed);
        Assert.Contains(Descendants(form.SidePanelHost), control => control.Text == Ui.ElectricalEmpty);
        Assert.DoesNotContain(Descendants(form), control => control is CheckBox);
    }

    [Fact]
    public void Task2_FromTheText_GivesTheResultInThePanel()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Ui.ElectricalExample2Task;

        Assert.True(form.Solve());

        string[] texts = [.. form.StepTexts];
        Assert.Contains(texts, text => text.Contains("Wstęp teoretyczny", StringComparison.Ordinal));
        Assert.Contains(texts, text => text.Contains("Wynik", StringComparison.Ordinal));
        Assert.Contains(texts, text => text.Contains("u_C(t)", StringComparison.Ordinal) || text.Contains("uC(t)", StringComparison.Ordinal) || text.Contains("u_C", StringComparison.Ordinal));
        Assert.Equal(Ui.ElectricalSolved, form.Status);
    }

    [Fact]
    public void AMistake_GivesAPolishMessage()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = "e 1 0\r\nX 1 2\r\n";

        Assert.False(form.Solve());

        string[] texts = [.. form.StepTexts];
        Assert.Contains(Ui.TasksErrorsTitle, texts);
        Assert.Contains(texts, text => text.StartsWith("• Linia 2:", StringComparison.Ordinal));
        Assert.Equal(Ui.ElectricalFailed, form.Status);
    }

    [Fact]
    public void TheWindow_AlwaysAsksForEverything_InOrder()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = "e 1 0\r\nC 1 2\r\nR 2 3\r\nL 3 0\r\nwyjście: uR\r\npolicz: transmitancja\r\n";

        Assert.EndsWith("policz: równanie, transmitancja, stan\n", form.TaskText(), StringComparison.Ordinal);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Count(form.TaskText(), "policz:"));

        form.ScriptText = Ui.ElectricalExample2Task;
        Assert.EndsWith("policz: równanie, transmitancja, odpowiedź, stan\n", form.TaskText(), StringComparison.Ordinal);
        Assert.True(form.Solve());
        Assert.Single(form.LastResult!.Solutions);
    }

    [Fact]
    public void ALineOfQuestions_IsNotShown()
    {
        using ElectricalForm form = new(Theme.Light);

        form.LoadExample(Ui.ElectricalExample2Task);

        Assert.DoesNotContain("policz", form.ScriptText, StringComparison.Ordinal);
        Assert.Equal("a\r\nb", ElectricalForm.WithoutAsk("a\r\npolicz: stan\r\nb"));
    }

    [Fact]
    public void EveryExample_IsSolved()
    {
        using ElectricalForm form = new(Theme.Light);

        foreach ((ToolStripMenuItem item, string task) in form.Examples)
        {
            form.LoadExample(task);
            Assert.True(form.Solve(), item.Text);
        }
    }

    [Fact]
    public void EveryControl_HasAnAccessibleName()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Ui.ElectricalExample4Task;
        _ = form.Solve();

        Control[] unnamed = [.. Descendants(form).Where(control => string.IsNullOrWhiteSpace(control.AccessibleName))];

        Assert.True(unnamed.Length == 0, "Without AccessibleName: " + string.Join(", ", unnamed.Select(c => $"{c.GetType().Name} {c.Name}")));
    }
}
