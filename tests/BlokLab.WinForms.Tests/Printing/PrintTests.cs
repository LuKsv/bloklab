using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Printing;

namespace BlokLab.WinForms.Tests.Printing;

public class PrintTests
{
    private static MainForm Solved(string example = "01-pojedyncza-petla.blok")
    {
        var form = new MainForm(() => false);
        form.OpenExample(example);
        Assert.True(form.Solve());
        return form;
    }

    [Fact]
    public void Model_HasTheTitleTheDiagramAndTheThreeMethodsForEveryPair()
    {
        using MainForm form = Solved();
        TransferSolutions pair = form.Solutions.Transfers[0];

        PrintItem[] items = [.. SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers)];

        Assert.Equal(new PrintItem.Heading(Ui.PrintTitle, 1), items[0]);
        string[] headings = [.. items.OfType<PrintItem.Heading>().Select(heading => heading.Text)];
        Assert.Contains(Ui.PrintDiagram, headings);
        Assert.Contains(string.Format(Ui.PrintTransfer, $"{pair.OutputName}/{pair.InputName}"), headings);
        Assert.Contains(Ui.PrintMethodReduction, headings);
        Assert.Contains(Ui.PrintMethodMason, headings);
        Assert.Contains(Ui.PrintMethodEquations, headings);
        Assert.Contains(items.OfType<PrintItem.Formula>(), formula => ReferenceEquals(formula.Node, pair.Equation));
    }

    [Fact]
    public void Model_HasAPictureAfterEveryStepThatHasOne_AndTheStepsInOrder()
    {
        using MainForm form = Solved("05-rownolegle-ze-sprzezeniem.blok");
        SolutionStep[] steps = [.. form.Solutions.Transfers[0].Reduction!.Steps];

        PrintItem[] items = [.. SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers)];

        Assert.Equal(1 + steps.Count(step => step.Snapshot is not null), items.OfType<PrintItem.Picture>().Count());
        string[] stepHeadings = [.. items.OfType<PrintItem.Heading>().Where(heading => heading.Level == 4 && heading.Text.StartsWith("Krok ", StringComparison.Ordinal)).Select(heading => heading.Text)];
        Assert.Equal(steps.Select(step => string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title)), stepHeadings);
    }

    [Fact]
    public void Layout_KeepsTheOrder_FitsThePages_AndNeverLeavesAHeadingAlone()
    {
        using MainForm form = Solved("07-ogata-zazebione.blok");
        PrintItem[] items = [.. SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers)];
        using var layout = new PrintLayout(700, 900);

        var pages = layout.Layout(items);

        Assert.True(pages.Length > 1);
        Assert.Equal(items, pages.SelectMany(page => page.Items.Select(placed => placed.Item)).ToArray());
        foreach (PrintedPage page in pages)
        {
            Assert.All(page.Items, placed => Assert.True(placed.Y + placed.Height <= 900.01F || page.Items.Length == 1, $"{placed.Item} sticks out"));
            Assert.False(page.Items[^1].Item is PrintItem.Heading, "A heading is alone at the bottom of a page.");
            Assert.Equal(0F, page.Items[0].Y);
        }
    }

    [Fact]
    public void Layout_OfAWideFormula_ShrinksIt_SoItFits()
    {
        using MainForm form = Solved("07-ogata-zazebione.blok");
        using var narrow = new PrintLayout(120, 900);
        using var wide = new PrintLayout(700, 900);
        PrintItem.Formula formula = SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers).OfType<PrintItem.Formula>().First();

        Assert.True(narrow.HeightOf(formula) <= wide.HeightOf(formula) + 1F);
        Assert.True(narrow.HeightOf(formula) > 0);
    }

    [Fact]
    public void Picture_IsScaledDownToThePage()
    {
        using MainForm form = Solved();
        PrintItem.Picture picture = SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers).OfType<PrintItem.Picture>().First();
        using var layout = new PrintLayout(400, 120);

        SizeF size = layout.PictureSize(picture);

        Assert.True(size.Height <= 120.01F);
        Assert.True(size.Width <= 400F);
    }

    [Fact]
    public void DrawPage_PaintsSomethingOnWhitePaper()
    {
        using MainForm form = Solved();
        using var layout = new PrintLayout(700, 900);
        layout.Layout(SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers));
        using var bitmap = new Bitmap(700, 900);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            layout.DrawPage(g, 0);
        }

        bool dark = false;
        for (int y = 0; y < bitmap.Height && !dark; y += 2)
        {
            for (int x = 0; x < bitmap.Width && !dark; x += 2)
            {
                dark = bitmap.GetPixel(x, y).GetBrightness() < 0.4F;
            }
        }

        Assert.True(dark);
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.DrawPage(Graphics.FromImage(bitmap), layout.Pages.Length));
    }

    [Fact]
    public void MainForm_HasNothingToPrintBeforeSolving_AndADocumentAfter()
    {
        using var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");

        Assert.Null(form.CreatePrintDocument());
        Assert.Equal(Ui.PrintNothing, form.LastNotice);
        Assert.True(form.Solve());
        using SolutionPrintDocument? document = form.CreatePrintDocument();

        Assert.NotNull(document);
        Assert.Equal(Ui.PrintDocumentName, document.DocumentName);
        Assert.Equal(Ui.PrintTitle, ((PrintItem.Heading)document.Items[0]).Text);
    }

    [Fact]
    public void FileMenu_HasPreviewAndPrint_BeforeExit()
    {
        using var form = new MainForm(() => false);

        string[] texts = [.. form.MainMenuStrip!.Items.Cast<ToolStripItem>().OfType<ToolStripMenuItem>().First().DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text ?? "")];

        Assert.Equal([Ui.MenuNew, Ui.MenuOpen, Ui.MenuRecent, Ui.MenuSave, Ui.MenuSaveAs, Ui.MenuExamples, Ui.MenuPhoto, Ui.MenuExport, Ui.MenuCopyPicture, Ui.MenuCopySolution, Ui.MenuPrintPreview, Ui.MenuPrint, Ui.MenuSavePdf, Ui.MenuSettings, Ui.MenuChangeSection, Ui.MenuExit], texts);
    }
}
