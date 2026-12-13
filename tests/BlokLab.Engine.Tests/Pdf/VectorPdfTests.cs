using System.Text;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class VectorPdfTests
{
    private static byte[] Sample(out PdfFont font)
    {
        var document = new PdfDocument("Zażółć gęślą jaźń");
        font = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfPage page = document.AddPage();
        page.FillColor(PdfColor.Black).Text(font, 12, 72, 100, "Zażółć gęślą jaźń: ąćęłńóśźż ĄĆĘŁŃÓŚŹŻ");
        page.LineWidth(1).StrokeColor(new PdfColor(200, 0, 0)).Line(72, 120, 300, 120);
        page.Rectangle(72, 140, 100, 40).Stroke();
        page.Circle(200, 160, 20).FillAndStroke();
        document.AddPage().Text(font, 10, 50, 50, "Druga strona");
        return document.ToBytes();
    }

    [Fact]
    public void ThePdf_HasTheHeaderThePagesAndAValidCrossReferenceTable()
    {
        byte[] pdf = Sample(out _);
        string text = PdfTestKit.Latin1(pdf);

        Assert.StartsWith("%PDF-1.4", text, StringComparison.Ordinal);
        Assert.EndsWith("%%EOF\n", text, StringComparison.Ordinal);
        Assert.Contains("/Count 2", text, StringComparison.Ordinal);
        int xref = int.Parse(text[(text.LastIndexOf("startxref\n", StringComparison.Ordinal) + 10)..].Split('\n')[0], System.Globalization.CultureInfo.InvariantCulture);
        string[] lines = text[xref..].Split('\n');
        int objects = int.Parse(lines[1].Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
        for (int number = 1; number < objects; number++)
        {
            int offset = int.Parse(lines[2 + number][..10], System.Globalization.CultureInfo.InvariantCulture);
            Assert.StartsWith($"{number} 0 obj", text[offset..], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheText_CanBeExtracted_WithPolishLetters()
    {
        byte[] pdf = Sample(out _);

        string extracted = PdfTestKit.ExtractText(pdf);

        Assert.Contains("Zażółć gęślą jaźń: ąćęłńóśźż ĄĆĘŁŃÓŚŹŻ", extracted, StringComparison.Ordinal);
        Assert.Contains("Druga strona", extracted, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageContent_HasTheDrawingCommands_WithYGrowingDownwards()
    {
        byte[] pdf = Sample(out _);

        string content = string.Join("\n", PdfTestKit.Streams(pdf).Select(stream => Encoding.ASCII.GetString(stream)).Where(s => s.Contains(" cm\n", StringComparison.Ordinal)));

        Assert.Contains("1 0 0 -1 0 841.89 cm", content, StringComparison.Ordinal);
        Assert.Contains("72 120 m\n300 120 l\nS", content, StringComparison.Ordinal);
        Assert.Contains("72 140 100 40 re", content, StringComparison.Ordinal);
        Assert.Contains("0.784 0 0 RG", content, StringComparison.Ordinal);
        Assert.Contains("1 0 0 -1 72 100 Tm", content, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEmbeddedFont_IsASubset_SmallerThanTheWholeFile_AndStillReadable()
    {
        byte[] pdf = Sample(out PdfFont font);
        TrueTypeFont arial = PdfTestKit.Arial();
        byte[] whole = File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"));

        byte[] subset = arial.Subset(font.UsedGlyphs.Keys);

        Assert.True(subset.Length < whole.Length / 4, $"{subset.Length} vs {whole.Length}");
        var reread = new TrueTypeFont(subset);
        Assert.Equal(arial.GlyphCount, reread.GlyphCount);
        foreach (int glyph in font.UsedGlyphs.Keys)
        {
            Assert.Equal(arial.AdvanceWidth(glyph), reread.AdvanceWidth(glyph));
        }

        Assert.True(pdf.Length < whole.Length / 4, $"The whole PDF is {pdf.Length} bytes");
    }

    [Fact]
    public void TheWidths_FollowTheFont()
    {
        TrueTypeFont arial = PdfTestKit.Arial();

        // In Arial the digits are 556/1000 em wide and the space 278/1000.
        Assert.Equal(556 * 10 / 1000d * 3, arial.Measure("123", 10), 0.05);
        Assert.Equal(278 / 1000d * 10, arial.Measure(" ", 10), 0.05);
        Assert.True(arial.Measure("W", 10) > arial.Measure("i", 10));
        Assert.NotEqual(0, arial.GlyphIndex('ł'));
        Assert.NotEqual(arial.GlyphIndex('a'), arial.GlyphIndex('ą'));
        Assert.Equal(0, arial.GlyphIndex(0x10FFFF));
    }

    [Fact]
    public void CompositeGlyphs_KeepTheirParts()
    {
        TrueTypeFont arial = PdfTestKit.Arial();
        // "ą" is a base letter with an ogonek: after the cut it still has outline data (not an empty glyph).
        int glyph = arial.GlyphIndex('ą');

        var reread = new TrueTypeFont(arial.Subset([glyph]));

        Assert.True(reread.AdvanceWidth(glyph) > 0);
        Assert.True(arial.Subset([glyph]).Length > arial.Subset([]).Length);
    }

    [Fact]
    public void ABrokenFont_AndAnEmptyDocument_AreRejectedInPolish()
    {
        Assert.Contains("TrueType", Assert.Throws<ArgumentException>(() => new TrueTypeFont([1, 2, 3])).Message, StringComparison.Ordinal);
        Assert.Contains("co najmniej jedną", Assert.Throws<InvalidOperationException>(() => new PdfDocument("T").ToBytes()).Message, StringComparison.Ordinal);
    }
}
