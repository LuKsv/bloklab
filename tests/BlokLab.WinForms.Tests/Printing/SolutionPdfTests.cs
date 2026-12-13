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
    public void TheVectorPdf_HasACoverPage_TheFileNameInTheHeader_AndNumbersThatCountTheCover()
    {
        using MainForm form = Solved("05-rownolegle-ze-sprzezeniem.blok");

        byte[] pdf = SolutionPdfExporter.TryRenderVector(form.Solutions.SolvedDiagram!, form.Solutions.Transfers, "T", "moje-zadanie.pdf")!;

        string text = Encoding.Latin1.GetString(pdf);
        int pages = int.Parse(System.Text.RegularExpressions.Regex.Match(text, @"/Count (\d+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(pages >= 3, $"{pages} pages");
        Assert.Contains($"{Ui.PdfCoverTitle}", Decoded(pdf), StringComparison.Ordinal);
        Assert.Contains($"Strona 2 z {pages}", Decoded(pdf), StringComparison.Ordinal);
        Assert.Contains("moje-zadanie.pdf", Decoded(pdf), StringComparison.Ordinal);
        Assert.Contains(Ui.PdfCoverResult, Decoded(pdf), StringComparison.Ordinal);
    }

    // The text of the whole file as a reader would copy it (glyph numbers mapped back through the ToUnicode tables).
    private static string Decoded(byte[] pdf)
    {
        string content = Inflated(pdf);
        Dictionary<int, string> map = [];
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(content, "<([0-9A-F]{4})> <([0-9A-F]+)>"))
        {
            map[Convert.ToInt32(m.Groups[1].Value, 16)] = Encoding.BigEndianUnicode.GetString(Convert.FromHexString(m.Groups[2].Value));
        }

        var text = new StringBuilder();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(content, "<([0-9A-F]+)> Tj"))
        {
            string hex = m.Groups[1].Value;
            for (int i = 0; i + 4 <= hex.Length; i += 4)
            {
                text.Append(map.GetValueOrDefault(Convert.ToInt32(hex.Substring(i, 4), 16), "?"));
            }

            text.Append("|");
        }

        return text.ToString();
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
