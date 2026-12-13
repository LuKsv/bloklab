using System.Text;
using BlokLab.WinForms.Printing;

namespace BlokLab.WinForms.Tests.Printing;

public class SolutionPdfTests
{
    [Fact]
    public void ASolvedDiagram_GivesAPdfWithAsManyPagesAsThePreview()
    {
        using var form = new MainForm(() => false);
        form.OpenExample("05-rownolegle-ze-sprzezeniem.blok");
        Assert.True(form.Solve());

        byte[] pdf = SolutionPdfExporter.Render(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "Zażółć");

        string text = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", text, StringComparison.Ordinal);
        int pages = text.Split("/Type /Page /Parent", StringSplitOptions.None).Length - 1;
        using var layout = new PrintLayout(674F, 1123F - 120F - 24F);
        layout.Layout(SolutionPrintModel.Build(form.Solutions.SolvedDiagram!, form.Solutions.Transfers));
        Assert.Equal(layout.Pages.Length, pages);
        Assert.True(pages >= 1);
    }

    [Fact]
    public void SavingWithoutASolution_WritesNothing_AndSaysSo()
    {
        using var form = new MainForm(() => false);
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.pdf");

        Assert.False(form.SaveSolutionPdf(path));

        Assert.False(File.Exists(path));
    }

    [Fact]
    public void SavingASolution_WritesAReadablePdfFile()
    {
        using var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        string path = Path.Combine(Path.GetTempPath(), $"bloklab-{Guid.NewGuid():N}.pdf");
        try
        {
            Assert.True(form.SaveSolutionPdf(path));
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(path), 0, 5));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
