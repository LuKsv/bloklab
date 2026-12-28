using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Pdf;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The PDF of a whole set (LDZ-018): one section per task, every formula laid out without an error, the plot of every
/// equation, a file a reader opens (the header, the pages), and the crib with only the results.
/// </summary>
public sealed class TaskSetPdfTests
{
    // Set 1 of the user's sheet (docs/STYL.md §4).
    private const string Set1 = """
        1. F(s) = 2/(s^2(3s+1))
        2. Y(s) = 2/((s+2)(s-3)^2)
        3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2
        4. 3x' + e^(-t) + x = 4, x(0+) = 1
        5. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        """;

    private static IReadOnlyList<SolvedSetTask> Solved() => SetTaskSolver.SolveAll(TaskSetParser.Split(Set1));

    private static List<List<PdfBlock>> Sections(IReadOnlyList<PdfBlock> blocks)
    {
        var sections = new List<List<PdfBlock>>();
        foreach (PdfBlock block in blocks)
        {
            if (block is PdfBlock.Heading { Level: 1 })
            {
                sections.Add([]);
            }

            sections[^1].Add(block);
        }

        return sections;
    }

    private static int Pages(byte[] pdf) => Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type /Page\b").Count;

    [Fact]
    public void EveryTask_IsSolved_AndHasItsOwnSection()
    {
        IReadOnlyList<SolvedSetTask> tasks = Solved();
        IReadOnlyList<PdfBlock> blocks = TaskSetPdfExporter.Blocks(tasks, resultsOnly: false);

        Assert.All(tasks, task => Assert.Null(task.Error));
        Assert.Equal(["Zadanie 1", "Zadanie 2", "Zadanie 3", "Zadanie 4", "Zadanie 5", "Zadanie 6"], blocks.OfType<PdfBlock.Heading>().Where(h => h.Level == 1).Select(h => h.Text));
        Assert.Equal(4, blocks.OfType<PdfBlock.Drawing>().Count());
        Assert.All(Sections(blocks), section => Assert.Contains(section, block => block is PdfBlock.Formula { Node: BlokLab.Algebra.Display.MathNode.Boxed }));
        Assert.Equal(6, TaskSetPdfExporter.Blocks(tasks, resultsOnly: true).OfType<PdfBlock.Formula>().Count(f => f.Node is BlokLab.Algebra.Display.MathNode.Boxed));
    }

    [Fact]
    public void TheNotebook_HasTheSameBlocksAsTheWindow_InTheOrderOfTheNotebook()
    {
        IReadOnlyList<SolvedSetTask> tasks = Solved();
        List<List<PdfBlock>> sections = Sections(TaskSetPdfExporter.Blocks(tasks, resultsOnly: false, notebook: true));

        Assert.Equal(6, sections.Count);
        for (int i = 0; i < 6; i++)
        {
            List<PdfBlock> section = sections[i];
            Assert.Equal($"Zadanie {i + 1}", ((PdfBlock.Heading)section[0]).Text);
            Assert.IsType<PdfBlock.Line>(section[1]);
            Assert.IsType<PdfBlock.Formula>(section[2]);
            List<string> headings = [.. section.OfType<PdfBlock.Heading>().Skip(1).Select(heading => heading.Text)];
            Assert.Equal(Ui.SolutionResultTitle, headings[0]);
            Assert.Single(headings, text => text == Ui.LaplaceNotebookCheck);
            Assert.True(headings.IndexOf(Ui.SolutionResultTitle) < headings.IndexOf(Ui.LaplaceNotebookCheck));
            Assert.Single(section.OfType<PdfBlock.Formula>(), formula => BlokLab.Algebra.Display.UnicodeFormatter.Format(formula.Node).Contains('⟦', StringComparison.Ordinal));
            Assert.DoesNotContain(section, block => block is PdfBlock.Heading { Level: 2 });
            var notebook = NotebookBlockTexts(tasks[i]);
            Assert.Equal(notebook, section.Skip(2).Where(block => block is not PdfBlock.Drawing).Select(Text));
        }

        Assert.Equal(4, sections.Sum(section => section.OfType<PdfBlock.Drawing>().Count()));
    }

    private static List<string> NotebookBlockTexts(SolvedSetTask task) =>
    [
        .. BlokLab.WinForms.Solving.NotebookBlock.Of(task.Solution!, task.Task.Number).Skip(1).Select(block => block switch
        {
            BlokLab.WinForms.Solving.NotebookBlock.Heading heading => heading.Text,
            BlokLab.WinForms.Solving.NotebookBlock.Line line => line.Content.ToPlainText(),
            BlokLab.WinForms.Solving.NotebookBlock.Remark remark => remark.Text,
            BlokLab.WinForms.Solving.NotebookBlock.Verdict verdict => "→ " + verdict.Text,
            BlokLab.WinForms.Solving.NotebookBlock.Formula formula => BlokLab.Algebra.Display.UnicodeFormatter.Format(formula.Node),
            _ => "?",
        }),
    ];

    private static string Text(PdfBlock block) => block switch
    {
        PdfBlock.Heading heading => heading.Text,
        PdfBlock.Prose prose => prose.Content.ToPlainText(),
        PdfBlock.Line line => line.Text,
        PdfBlock.Formula formula => BlokLab.Algebra.Display.UnicodeFormatter.Format(formula.Node),
        _ => "?",
    };

    [Fact]
    public void TheWindow_WritesTheNotebook_WhenTheNotebookIsChosen()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));
        string path = Path.Combine(Path.GetTempPath(), "bloklab-notebook-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            Assert.True(form.SavePdf(path, resultsOnly: false));
            byte[] cards = File.ReadAllBytes(path);
            form.Notebook = true;
            Assert.True(form.SavePdf(path, resultsOnly: false));
            byte[] notebook = File.ReadAllBytes(path);

            Assert.StartsWith("%PDF-", Encoding.Latin1.GetString(notebook), StringComparison.Ordinal);
            Assert.True(Pages(notebook) > 1);
            Assert.NotEqual(cards.Length, notebook.Length);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void EveryFormula_IsLaidOutWithoutAnError()
    {
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        var document = new PdfDocument("Wzory");
        PdfFont font = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(fonts, "arial.ttf"))), "Arial");
        var layout = new MathPdfLayout(font);

        PdfBlock.Formula[] formulas = [.. TaskSetPdfExporter.Blocks(Solved(), resultsOnly: false).OfType<PdfBlock.Formula>()];

        Assert.True(formulas.Length > 30, $"{formulas.Length} formulas");
        Assert.All(formulas, formula =>
        {
            MathBox box = layout.Layout(formula.Node, 11);
            Assert.True(box.Width > 0 && box.Height > 0);
        });
    }

    [Fact]
    public void TheFile_OpensInAReader_AndTheCribIsShorter()
    {
        IReadOnlyList<SolvedSetTask> tasks = Solved();

        byte[] full = TaskSetPdfExporter.Render("Zestaw 1", tasks, resultsOnly: false)!;
        byte[] crib = TaskSetPdfExporter.Render("Zestaw 1", tasks, resultsOnly: true)!;

        string text = Encoding.Latin1.GetString(full);
        Assert.StartsWith("%PDF-1.4", text, StringComparison.Ordinal);
        Assert.EndsWith("%%EOF", text.TrimEnd(), StringComparison.Ordinal);
        Assert.True(Pages(full) >= 1 + 6, $"{Pages(full)} pages");
        Assert.True(Pages(crib) < Pages(full), $"crib {Pages(crib)}, full {Pages(full)}");
        Assert.Contains("/Count", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ABrokenTask_ShowsWhy_AndTheOthersAreStillThere()
    {
        IReadOnlyList<SolvedSetTask> tasks = SetTaskSolver.SolveAll(TaskSetParser.Split("1. x' + = 2\n2. x' + 2x = 0, x(0+) = 1"));

        IReadOnlyList<PdfBlock> blocks = TaskSetPdfExporter.Blocks(tasks, resultsOnly: true);

        Assert.NotNull(tasks[0].Error);
        Assert.Contains(blocks.OfType<PdfBlock.Line>(), line => line.Text.StartsWith("Nie rozwiązano: ", StringComparison.Ordinal));
        Assert.Equal(2, blocks.OfType<PdfBlock.Heading>().Count(h => h.Level == 1));
    }

    [Fact]
    public void TheWindow_SavesThePdfOfItsSet()
    {
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.pdf");
        try
        {
            using var form = new LaplaceForm(Theme.Light);
            Assert.False(form.SavePdf(path, resultsOnly: false));
            Assert.Equal(Ui.LaplacePdfNothing, form.StatusText);

            Assert.True(form.LoadSet(Set1));
            Assert.True(form.SavePdf(path, resultsOnly: false));

            Assert.StartsWith("%PDF", Encoding.Latin1.GetString(File.ReadAllBytes(path)), StringComparison.Ordinal);
            Assert.Equal(6, form.SolvedTasks().Count);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
