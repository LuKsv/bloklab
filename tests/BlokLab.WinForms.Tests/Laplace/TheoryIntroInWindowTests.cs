using System.Text;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Pdf;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// „Wstęp teoretyczny” in the window and in the PDF (LDZ-033): the switch in the status bar with four levels, the
/// introduction folded and unfolded above the solution, remembered by the window, and in the PDF of a set once at the
/// beginning or at every task.
/// </summary>
public sealed class TheoryIntroInWindowTests : IDisposable
{
    private const string Set1 = """
        1. F(s) = 2/(s^2(3s+1))
        2. Y(s) = 2/((s+2)(s-3)^2)
        3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2
        4. 3x' + e^(-t) + x = 4, x(0+) = 1
        5. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        """;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bloklab-theory-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static ToolStripMenuItem Item(LaplaceForm form, int index) => (ToolStripMenuItem)form.TheoryDropDown.DropDownItems[index];

    [Fact]
    public void TheIntroduction_AppearsFoldsAndDisappears()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.Show();
        Assert.True(form.LoadSet(Set1));
        form.SetList.SelectedIndex = 0;
        Assert.Null(form.TheoryIntro);
        Assert.Equal(Ui.LaplaceTheoryOff, form.TheoryDropDown.Text);

        Item(form, 0).PerformClick();

        TheoryIntroView intro = Assert.IsType<TheoryIntroView>(form.TheoryIntro);
        Assert.Same(intro, form.TheoryIntro);
        Assert.True(intro.Expanded);
        Assert.NotEmpty(intro.Formulas);
        Assert.Equal("Wstęp: " + Ui.LaplaceTheoryExplained, form.TheoryDropDown.Text);
        Assert.True(Item(form, 0).Checked);
        Assert.Contains(form.StepTexts, text => text == Ui.LaplaceTheoryExpanded);

        intro.ToggleButton.PerformClick();

        Assert.False(intro.Expanded);
        Assert.Equal(Ui.LaplaceTheoryCollapsed, intro.ToggleButton.Text);

        Item(form, 0).PerformClick();

        Assert.Null(form.TheoryIntro);
        Assert.Equal(Ui.LaplaceTheoryOff, form.TheoryDropDown.Text);
    }

    [Fact]
    public void TheLevels_GiveLongerIntroductions_AndALevelTurnsTheIntroductionOn()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));
        form.SetList.SelectedIndex = 5;
        var counts = new List<int>();

        for (int level = 0; level < TheoryIntroLevels.Count; level++)
        {
            Item(form, 2 + level).PerformClick();
            Assert.True(form.TheoryIntroShown);
            Assert.Equal(level, form.TheoryIntroLevel);
            Assert.True(Item(form, 2 + level).Checked);
            counts.Add(form.TheoryIntro!.Formulas.Count());
        }

        Assert.True(counts[0] <= counts[1] && counts[1] < counts[2] && counts[2] < counts[3], string.Join(", ", counts));
    }

    [Fact]
    public void TheChoice_IsRememberedByTheWindow()
    {
        var store = new LaplaceWindowSettingsStore(Path.Combine(_folder, "laplace.json"));
        using (LaplaceForm first = new(Theme.Light, store))
        {
            first.Show();
            first.TheoryIntroLevel = 2;
            first.TheoryIntroShown = true;
            first.Close();
        }

        LaplaceWindowSettings saved = Assert.IsType<LaplaceWindowSettings>(store.Load());
        Assert.True(saved.TheoryIntro);
        Assert.Equal(2, saved.TheoryLevel);
        using LaplaceForm second = new(Theme.Light, store);
        second.Show();

        Assert.True(second.TheoryIntroShown);
        Assert.Equal(2, second.TheoryIntroLevel);
        Assert.Equal("Wstęp: " + Ui.LaplaceTheoryDerivations, second.TheoryDropDown.Text);
    }

    [Fact]
    public void ThePdf_HasTheChapter_OnceWithoutRepeating_OrAtEveryTask()
    {
        IReadOnlyList<SolvedSetTask> tasks = SetTaskSolver.SolveAll(TaskSetParser.Split(Set1));

        IReadOnlyList<PdfBlock> once = TaskSetPdfExporter.Blocks(tasks, resultsOnly: false, theoryLevel: 1, introOnce: true);
        IReadOnlyList<PdfBlock> each = TaskSetPdfExporter.Blocks(tasks, resultsOnly: false, theoryLevel: 1, introOnce: false);
        IReadOnlyList<PdfBlock> none = TaskSetPdfExporter.Blocks(tasks, resultsOnly: false);

        Assert.Equal(new PdfBlock.Heading(Ui.LaplaceTheoryTitle, 1), once[0]);
        Assert.IsType<PdfBlock.Prose>(once[1]);
        int firstTask = once.ToList().FindIndex(block => block is PdfBlock.Heading { Level: 1, Text: "Zadanie 1" });
        List<string> chapter = [.. once.Take(firstTask).OfType<PdfBlock.Formula>().Select(formula => UnicodeFormatter.Format(formula.Node))];
        Assert.NotEmpty(chapter);
        Assert.Equal(chapter.Count, chapter.Distinct(StringComparer.Ordinal).Count());
        Assert.Single(once, block => block is PdfBlock.Heading { Text: Ui.LaplaceTheoryTitle });
        Assert.Contains(chapter, text => text.Contains("s²", StringComparison.Ordinal));

        Assert.Equal(6, each.Count(block => block is PdfBlock.Heading { Level: 4, Text: Ui.LaplaceTheoryTitle }));
        Assert.True(each.OfType<PdfBlock.Formula>().Count() > once.OfType<PdfBlock.Formula>().Count());
        Assert.DoesNotContain(none, block => block is PdfBlock.Heading { Text: Ui.LaplaceTheoryTitle });
        Assert.DoesNotContain(TaskSetPdfExporter.Blocks(tasks, resultsOnly: true, theoryLevel: 1), block => block is PdfBlock.Heading { Text: Ui.LaplaceTheoryTitle });
    }

    [Fact]
    public void SavingThePdf_AsksWhereTheIntroductionGoes_OnlyWhenItIsOn()
    {
        string path = Path.Combine(_folder, "zestaw.pdf");
        Directory.CreateDirectory(_folder);
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));
        int asked = 0;
        bool? answer = null;
        form.AskIntroOnce = () =>
        {
            asked++;
            return answer;
        };
        form.PickPdfPath = () => path;

        form.SavePdfMenuItem.PerformClick();
        Assert.Equal(0, asked);
        Assert.True(File.Exists(path));
        long without = new FileInfo(path).Length;
        File.Delete(path);

        form.TheoryIntroShown = true;
        form.SavePdfMenuItem.PerformClick();
        Assert.Equal(1, asked);
        Assert.False(File.Exists(path));

        answer = false;
        form.SavePdfMenuItem.PerformClick();
        Assert.Equal(2, asked);
        long atEveryTask = new FileInfo(path).Length;

        answer = true;
        form.SavePdfMenuItem.PerformClick();
        long once = new FileInfo(path).Length;

        Assert.StartsWith("%PDF", Encoding.Latin1.GetString(File.ReadAllBytes(path)), StringComparison.Ordinal);
        Assert.True(without < once && once < atEveryTask, $"{without}, {once}, {atEveryTask}");
    }

    [Fact]
    public void TheDialog_ChoosesOnceByDefault()
    {
        using var dialog = new PdfIntroForm(Theme.Dark);

        Assert.True(dialog.Once);
        dialog.Once = false;
        Assert.False(dialog.Once);
        Assert.Equal(Ui.LaplacePdfIntroTitle, dialog.Text);
    }
}
