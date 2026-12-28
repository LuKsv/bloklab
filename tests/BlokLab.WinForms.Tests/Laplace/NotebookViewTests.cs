using BlokLab.Algebra.Display;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The view „Zeszyt” (LDZ-037): the solution as in the notebook, „Zadanie N”, the lines one under another, „Wynik” in a
/// frame, „Uwagi”, one „Sprawdzenie” with the verdicts; Widok → „Zeszyt” / „Karty kroków”, remembered by the window.
/// </summary>
public sealed class NotebookViewTests : IDisposable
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

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bloklab-notebook-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static List<string> Headings(IEnumerable<NotebookBlock> blocks) =>
        [.. blocks.OfType<NotebookBlock.Heading>().Select(heading => heading.Text)];

    [Fact]
    public void Task1_ByResidues_HasTheOrderOfTheNotebook_AndAFramedResult()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1.Replace("2/(s^2(3s+1))", "2/(s^2(3s+1))   (metodą residuów)", StringComparison.Ordinal)));
        form.SetList.SelectedIndex = 0;
        var blocks = NotebookBlock.Of(Assert.IsType<Engine.Solutions.Solution>(form.LastOriginal), 1);

        Assert.Equal(["Zadanie 1", Ui.SolutionResultTitle, Ui.LaplaceNotebookNotes, Ui.LaplaceNotebookCheck], Headings(blocks));
        Assert.IsType<NotebookBlock.Formula>(blocks[1]);
        int result = blocks.ToList().FindIndex(block => block is NotebookBlock.Heading { Text: var text } && text == Ui.SolutionResultTitle);
        int notes = blocks.ToList().FindIndex(block => block is NotebookBlock.Heading { Text: var text } && text == Ui.LaplaceNotebookNotes);
        var framed = blocks.Skip(result).Take(notes - result).OfType<NotebookBlock.Formula>().ToList();
        Assert.IsType<MathNode.Boxed>(framed[^1].Node);
        Assert.Single(blocks.OfType<NotebookBlock.Formula>(), formula => formula.Node is MathNode.Boxed);
        Assert.Contains(blocks, block => block is NotebookBlock.Line line && line.Content.ToPlainText().Contains("residu", StringComparison.OrdinalIgnoreCase));
        Assert.True(blocks.OfType<NotebookBlock.Verdict>().Count() >= 2);
        Assert.IsType<NotebookBlock.Verdict>(blocks[^1]);
    }

    [Fact]
    public void Task5_TheEquation_HasTheOrderOfTheNotebook_WithItsOwnFrame()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));
        form.SetList.SelectedIndex = 4;
        var blocks = NotebookBlock.Of(form.LastSolution!.Solution, 5);

        Assert.Equal(["Zadanie 5", Ui.SolutionResultTitle, Ui.LaplaceNotebookCheck], Headings(blocks));
        Assert.IsType<NotebookBlock.Formula>(blocks[1]);
        Assert.Contains(blocks, block => block is NotebookBlock.Formula { Node: var node } && UnicodeFormatter.Format(node).Contains('⟦', StringComparison.Ordinal));
        Assert.DoesNotContain(blocks, block => block is NotebookBlock.Formula { Node: MathNode.Boxed });
        int check = blocks.ToList().FindIndex(block => block is NotebookBlock.Heading { Text: var text } && text == Ui.LaplaceNotebookCheck);
        Assert.Contains(blocks.Skip(check), block => block switch
        {
            NotebookBlock.Verdict verdict => verdict.Text.Contains("zgodne", StringComparison.Ordinal),
            NotebookBlock.Line line => line.Content.ToPlainText().Contains("zgodne", StringComparison.Ordinal),
            _ => false,
        });
    }

    [Fact]
    public void TheMenu_SwitchesTheView_AndTheWindowShowsTheNotebook()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.True(form.LoadSet(Set1));
        form.SetList.SelectedIndex = 4;
        Assert.False(form.Notebook);
        Assert.True(form.ViewItems.Cards.Checked);
        Assert.DoesNotContain("Zadanie 5", form.StepTexts);

        form.ViewItems.Notebook.PerformClick();

        Assert.True(form.Notebook);
        Assert.True(form.ViewItems.Notebook.Checked);
        Assert.False(form.ViewItems.Cards.Checked);
        List<string> texts = [.. form.StepTexts];
        Assert.Equal("Zadanie 5", texts[0]);
        Assert.True(texts.IndexOf(Ui.SolutionResultTitle) < texts.IndexOf(Ui.LaplaceNotebookCheck));
        Assert.Single(texts, text => text == Ui.LaplaceNotebookCheck);

        form.ViewItems.Cards.PerformClick();

        Assert.False(form.Notebook);
        Assert.DoesNotContain("Zadanie 5", form.StepTexts);
    }

    [Fact]
    public void TheChoice_IsRememberedByTheWindow()
    {
        var store = new LaplaceWindowSettingsStore(Path.Combine(_folder, "laplace.json"));
        using (LaplaceForm first = new(Theme.Light, store))
        {
            first.Show();
            first.Notebook = true;
            first.Close();
        }

        Assert.True(Assert.IsType<LaplaceWindowSettings>(store.Load()).Notebook);
        using LaplaceForm second = new(Theme.Light, store);
        second.Show();

        Assert.True(second.Notebook);
        Assert.True(second.ViewItems.Notebook.Checked);
    }
}
