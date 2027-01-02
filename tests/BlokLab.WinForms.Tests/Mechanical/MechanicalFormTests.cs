using BlokLab.WinForms.Mechanical;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Mechanical;

/// <summary>The window of the section „Układy mechaniczne” (MEC-011): the notation in, the drawing and the solution out.</summary>
public sealed class MechanicalFormTests
{
    private static (string Title, string Task) Read(string path)
    {
        string[] lines = File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal).Trim('\n').Split('\n');
        string title = lines[0]["# tytuł: ".Length..];
        string task = string.Concat(lines.Where(line => !line.StartsWith('#')).Select(line => line + "\r\n"));
        return (title, task);
    }

    private static SectionRegistry Sections() =>
        SectionRegistry.Default(() => new Form(), () => new Form(), () => new Form(), () => new MechanicalForm(Theme.Light));

    [Fact]
    public void TheMechanicalCard_OpensTheWindow_AndIsThird()
    {
        SectionRegistry sections = Sections();

        using Form? window = sections.Open("mechanical");

        Assert.IsType<MechanicalForm>(window);
        Assert.True(sections.Find(StartSection.Mechanical)!.IsAvailable);
        Assert.Equal(StartSection.Mechanical, sections.All[2].Kind);
    }

    [Fact]
    public void WithoutAWindow_TheSectionIsStillAnnounced()
    {
        Assert.False(SectionRegistry.Default(() => new Form()).Find(StartSection.Mechanical)!.IsAvailable);
    }

    [Fact]
    public void TheWindow_IsTheCommonFrame()
    {
        using MechanicalForm form = new(Theme.Light);

        Assert.IsAssignableFrom<SectionShell>(form);
        Assert.Equal(Ui.MechanicalExample1Task, form.ScriptText);
    }

    [Fact]
    public void TheMenu_HasTheFilesOfTheExamples_InOrder()
    {
        using MechanicalForm form = new(Theme.Light);
        (string Title, string Task)[] files = [.. Directory.EnumerateFiles(RepositoryFiles.PathOf("examples/mechanika"), "*.mech").Order(StringComparer.Ordinal).Select(Read)];

        Assert.Equal(10, form.Examples.Count);
        Assert.Equal(files.Select(file => file.Task), form.Examples.Select(example => example.Task));
        Assert.Equal(files.Select(file => file.Title), form.Examples.Select(example => example.Item.Text));
    }

    [Fact]
    public void TheNotation_GivesTheDrawing()
    {
        using MechanicalForm form = new(Theme.Light);

        Assert.NotNull(form.Canvas.Drawing);
        Assert.Equal(2, form.Canvas.Drawing!.Links.Length);

        form.ScriptText = "k h 0\nb h 0\nm h\nwejście: F\nwyjście: h\n";
        Assert.Equal(2, form.Canvas.Drawing!.Links.Length);
        Assert.Single(form.Canvas.Drawing.Boxes, box => box.IsMass);
    }

    [Fact]
    public void AWrongNotation_KeepsTheLastDrawing()
    {
        using MechanicalForm form = new(Theme.Light);
        var before = form.Canvas.Drawing;

        form.ScriptText = "k h\n";

        Assert.Same(before, form.Canvas.Drawing);
    }

    [Fact]
    public void TheCanvas_RendersTheDrawing()
    {
        using MechanicalForm form = new(Theme.Light);

        using Bitmap picture = form.Canvas.Render();

        Assert.Equal(form.Canvas.Drawing!.Width, picture.Width);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(9)]
    public void EveryExample_IsSolved_WithSteps(int index)
    {
        using MechanicalForm form = new(Theme.Light);
        form.Show();

        form.LoadExample(form.Examples[index].Task);

        Assert.True(form.Solve());
        Assert.Equal(Ui.MechanicalSolved, form.Status);
        Assert.Contains(form.StepTexts, text => text.Contains("G(s)", StringComparison.Ordinal) || text.Contains("y(t)", StringComparison.Ordinal) || text.Contains("Transmitancja", StringComparison.Ordinal));
        form.Close();
    }

    [Fact]
    public void TheResponseExample_HasAPlot()
    {
        Assert.NotNull(MechanicalForm.ResponsePlotOf(Ui.MechanicalExample2Task));
        Assert.Null(MechanicalForm.ResponsePlotOf(Ui.MechanicalExample1Task));
    }

    [Fact]
    public void AnError_IsShownInPolish()
    {
        using MechanicalForm form = new(Theme.Light);
        form.Show();

        form.ScriptText = "k h\n";

        Assert.False(form.Solve());
        Assert.Equal(Ui.MechanicalFailed, form.Status);
        Assert.Contains(Ui.TasksErrorsTitle, form.StepTexts);
        Assert.DoesNotContain(form.StepTexts, text => text.Contains("exception", StringComparison.OrdinalIgnoreCase));
        form.Close();
    }
}
