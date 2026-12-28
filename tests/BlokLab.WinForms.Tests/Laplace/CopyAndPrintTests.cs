using System.Xml.Linq;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Printing;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// Edit → Kopiuj rozwiązanie / jako LaTeX / wykres and File → Drukuj of the window „Transformata Laplace’a” (LDZ-019):
/// what goes on a fake clipboard, and the pages of the printout (each task from a new page, as in the PDF).
/// </summary>
public sealed class CopyAndPrintTests
{
    private const string Set = """
        1. F(s) = 1/(s+1)
        2. x' + 2x = 0, x(0+) = 1
        3. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        """;

    private static (LaplaceForm Form, List<IDataObject> Data, List<string> Texts) Solved(string task)
    {
        var form = new LaplaceForm(Theme.Light);
        var data = new List<IDataObject>();
        var texts = new List<string>();
        form.CopyData = item => { data.Add(item); return true; };
        form.CopyToClipboard = text => { texts.Add(text); return true; };
        form.EquationText = task;
        Assert.True(form.Solve(), form.Problem);
        return (form, data, texts);
    }

    [Fact]
    public void Nothing_IsCopied_BeforeSolving()
    {
        using var form = new LaplaceForm(Theme.Light);
        int copies = 0;
        form.CopyData = _ => { copies++; return true; };

        Assert.False(form.CopySolution());
        Assert.False(form.CopyPlot());

        Assert.Equal(0, copies);
        Assert.Equal(Ui.LaplaceCopyPlotNothing, form.StatusText);
    }

    [Fact]
    public void TheSolution_IsCopiedAsUnicodeTextAndMathML()
    {
        (LaplaceForm form, List<IDataObject> data, _) = Solved("x' + 2x = 0, x(0+) = 1");
        using (form)
        {
            Assert.True(form.CopySolution());

            string text = Assert.IsType<string>(Assert.Single(data).GetData(DataFormats.UnicodeText));
            Assert.StartsWith(form.ShownSolution!.Title, text, StringComparison.Ordinal);
            Assert.EndsWith(Ui.PdfCoverResult + ": " + BlokLab.Algebra.Display.UnicodeFormatter.Format(form.ShownSolution!.Result) + "\r\n", text, StringComparison.Ordinal);
            var math = XElement.Parse(Assert.IsType<string>(data[0].GetData(SolutionCopy.MathMLFormat)));
            Assert.Equal("math", math.Name.LocalName);
            Assert.Equal("http://www.w3.org/1998/Math/MathML", math.Name.NamespaceName);
            Assert.True(math.Descendants(math.Name.Namespace + "mtr").Count() > 3);
            Assert.Equal(Ui.LaplaceStatusCopiedSolution, form.StatusText);
        }
    }

    [Fact]
    public void TheSolution_IsCopiedAsLatex_WithTheResultFramed()
    {
        (LaplaceForm form, _, List<string> texts) = Solved("x' + 2x = 0, x(0+) = 1");
        using (form)
        {
            Assert.True(form.CopyLatex());

            string latex = Assert.Single(texts);
            Assert.StartsWith("% ", latex, StringComparison.Ordinal);
            Assert.Contains(@"\[ ", latex, StringComparison.Ordinal);
            Assert.Contains(@"\boxed{", latex, StringComparison.Ordinal);
            Assert.Contains("e^{", latex, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ThePlot_IsCopiedAsAPicture()
    {
        (LaplaceForm form, List<IDataObject> data, _) = Solved("x' + 2x = 0, x(0+) = 1");
        using (form)
        {
            Assert.True(form.CopyPlot());

            using var picture = Assert.IsType<Bitmap>(Assert.Single(data).GetData(DataFormats.Bitmap));
            Assert.True(picture.Width >= 600 && picture.Height >= 300, $"{picture.Width}×{picture.Height}");
            Assert.Equal(Ui.LaplaceStatusCopiedPlot, form.StatusText);
        }
    }

    [Fact]
    public void AnOriginal_IsCopied_ButHasNoPlot()
    {
        (LaplaceForm form, List<IDataObject> data, _) = Solved("F(s) = 1/(s+1)");
        using (form)
        {
            Assert.True(form.CopySolution());
            Assert.False(form.CopyPlot());
            Assert.Single(data);
        }
    }

    [Fact]
    public void ThePrintout_HasTheItemsOfThePdf_EveryTaskFromANewPage()
    {
        IReadOnlyList<SolvedSetTask> tasks = SetTaskSolver.SolveAll(TaskSetParser.Split(Set));
        var items = TaskSetPrintModel.Build(tasks, resultsOnly: false);
        using var layout = new PrintLayout(700, 900);

        var pages = layout.Layout(items);

        Assert.Equal(2, items.Count(item => item is PrintItem.PageBreak));
        Assert.Equal(3, items.OfType<PrintItem.Heading>().Count(h => h.Level == 1));
        Assert.True(pages.Length >= 3, $"{pages.Length} pages");
        Assert.Equal(TaskSetPdfExporter.Blocks(tasks, false).OfType<BlokLab.Engine.Pdf.PdfBlock.Formula>().Count(), items.OfType<PrintItem.Formula>().Count());
        foreach (int first in Enumerable.Range(0, pages.Length).Where(i => pages[i].Items.Any(p => p.Item is PrintItem.Heading { Level: 1 })))
        {
            Assert.IsType<PrintItem.Heading>(pages[first].Items.First(p => p.Item is not PrintItem.PageBreak).Item);
        }
    }

    [Fact]
    public void TheWindow_PrintsItsSet()
    {
        using var form = new LaplaceForm(Theme.Light);
        Assert.Null(form.CreatePrintDocument());
        Assert.Equal(Ui.LaplacePdfNothing, form.StatusText);

        Assert.True(form.LoadSet(Set));
        using SolutionPrintDocument document = form.CreatePrintDocument()!;

        Assert.Equal(Ui.LaplacePrintDocumentName, document.DocumentName);
        Assert.Equal(3, document.Items.OfType<PrintItem.Heading>().Count(h => h.Level == 1));
    }
}
