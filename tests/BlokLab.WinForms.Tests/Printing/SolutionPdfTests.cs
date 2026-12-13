using System.IO.Compression;
using System.Text;
using BlokLab.WinForms.Printing;

namespace BlokLab.WinForms.Tests.Printing;

public class SolutionPdfTests
{
    private static MainForm Solved(string example)
    {
        var form = new MainForm(() => false);
        form.OpenExample(example);
        Assert.True(form.Solve());
        return form;
    }

    private static string Inflated(byte[] pdf)
    {
        string text = Encoding.Latin1.GetString(pdf);
        var all = new StringBuilder();
        int at = 0;
        while ((at = text.IndexOf(">>\nstream\n", at, StringComparison.Ordinal)) >= 0)
        {
            int start = at + 10;
            int end = text.IndexOf("\nendstream", start, StringComparison.Ordinal);
            string dictionary = text[text.LastIndexOf("<<", at, StringComparison.Ordinal)..at];
            if (dictionary.Contains("FlateDecode", StringComparison.Ordinal) && !dictionary.Contains("Length1", StringComparison.Ordinal))
            {
                using var input = new MemoryStream(pdf[start..end]);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                all.Append(Encoding.Latin1.GetString(output.ToArray())).Append('\n');
            }

            at = end;
        }

        return all.ToString();
    }

    [Fact]
    public void TheVectorPdf_HasRealText_Pages_AndIsSmallerThanThePictures()
    {
        using MainForm form = Solved("05-rownolegle-ze-sprzezeniem.blok");

        byte[] vector = SolutionPdfExporter.TryRenderVector(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "Zażółć")!;
        byte[] pictures = SolutionPdfExporter.RenderAsPictures(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "Zażółć");

        Assert.NotNull(vector);
        string text = Encoding.Latin1.GetString(vector);
        Assert.StartsWith("%PDF-1.4", text, StringComparison.Ordinal);
        Assert.Contains("/Subtype /CIDFontType2", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/DCTDecode", text, StringComparison.Ordinal);
        Assert.True(vector.Length < pictures.Length, $"vector {vector.Length} bytes, pictures {pictures.Length} bytes");
        string content = Inflated(vector);
        Assert.Contains(" Tj", content, StringComparison.Ordinal);
        Assert.Contains(" re\n", content, StringComparison.Ordinal);   // block rectangles of the diagrams
        Assert.Contains("/Count", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_UsesTheVectorWay_WhenTheFontsAreThere()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");

        byte[] pdf = SolutionPdfExporter.Render(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "T");

        Assert.Contains("/CIDFontType2", Encoding.Latin1.GetString(pdf), StringComparison.Ordinal);
    }

    [Fact]
    public void ThePictureWay_StillMakesAValidPdf()
    {
        using MainForm form = Solved("01-pojedyncza-petla.blok");

        byte[] pdf = SolutionPdfExporter.RenderAsPictures(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "T");

        Assert.Contains("/DCTDecode", Encoding.Latin1.GetString(pdf), StringComparison.Ordinal);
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
        using MainForm form = Solved("01-pojedyncza-petla.blok");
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
