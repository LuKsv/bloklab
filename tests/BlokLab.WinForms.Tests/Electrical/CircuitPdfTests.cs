using BlokLab.Editing.Circuits;
using BlokLab.Engine.Pdf;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The PDF of a solved circuit (ELE-020).</summary>
public class CircuitPdfTests
{
    [Fact]
    public void Task2_IsSavedAsAPdf()
    {
        using ElectricalForm form = new(Theme.Light);
        form.LoadExample(Ui.ElectricalExample2Task);
        Assert.True(form.Solve());
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-ele020-{Guid.NewGuid():N}.pdf");

        try
        {
            Assert.True(form.SaveSolutionPdf(path));

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.True(bytes.Length > 10_000);
            Assert.Equal(Ui.PdfSaved, form.Status);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void TheBlocks_HaveTheDrawingsOfTheSteps()
    {
        using ElectricalForm form = new(Theme.Light);
        form.LoadExample(Ui.ElectricalExample5Task);
        Assert.True(form.Solve());
        Solution solution = form.LastResult!.Solutions[0];

        IReadOnlyList<PdfBlock> blocks = SolutionPdfBlocks.Of(solution, CircuitPdfPainter.PictureOf);

        Assert.Equal(solution.Steps.Count(step => step.Snapshot is not null), blocks.OfType<PdfBlock.Drawing>().Count());
        Assert.NotEmpty(blocks.OfType<PdfBlock.Drawing>());
        Assert.Empty(SolutionPdfBlocks.Of(solution).OfType<PdfBlock.Drawing>());
    }

    [Fact]
    public void WithoutASolution_NothingIsSaved()
    {
        using ElectricalForm form = new(Theme.Light);
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-ele020-{Guid.NewGuid():N}.pdf");

        Assert.False(form.SaveSolutionPdf(path));

        Assert.False(File.Exists(path));
        Assert.Equal(Ui.ElectricalPdfNothing, form.Status);
    }
}
