using System.Text;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class ImagePdfWriterTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 0xFF, 0xD9];

    private static string Text(byte[] pdf) => Encoding.Latin1.GetString(pdf);

    [Fact]
    public void ThePdf_HasTheHeader_ThePages_AndTheEnd()
    {
        byte[] pdf = ImagePdfWriter.Write([new PdfImagePage(Jpeg, 100, 200), new PdfImagePage(Jpeg, 100, 200)], "Rozwiązanie");

        string text = Text(pdf);
        Assert.StartsWith("%PDF-1.4", text, StringComparison.Ordinal);
        Assert.EndsWith("%%EOF\n", text, StringComparison.Ordinal);
        Assert.Contains("/Count 2", text, StringComparison.Ordinal);
        Assert.Equal(2, text.Split("/Type /Page /Parent", StringSplitOptions.None).Length - 1);
        Assert.Contains("/Filter /DCTDecode", text, StringComparison.Ordinal);
        Assert.Contains("/MediaBox [0 0 595.28 841.89]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCrossReferenceTable_PointsAtEveryObject()
    {
        byte[] pdf = ImagePdfWriter.Write([new PdfImagePage(Jpeg, 10, 10)], "T");
        string text = Text(pdf);

        int xref = int.Parse(text[(text.LastIndexOf("startxref\n", StringComparison.Ordinal) + 10)..].Split('\n')[0], System.Globalization.CultureInfo.InvariantCulture);
        Assert.StartsWith("xref", text[xref..], StringComparison.Ordinal);
        string[] lines = text[xref..].Split('\n');
        int objects = int.Parse(lines[1].Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
        for (int number = 1; number < objects; number++)
        {
            int offset = int.Parse(lines[2 + number][..10], System.Globalization.CultureInfo.InvariantCulture);
            Assert.StartsWith($"{number} 0 obj", text[offset..], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheJpegBytes_AreStoredUnchanged_AndTheLengthMatches()
    {
        byte[] pdf = ImagePdfWriter.Write([new PdfImagePage(Jpeg, 10, 10)], "T");

        Assert.True(pdf.AsSpan().IndexOf(Jpeg) > 0);
        Assert.Contains($"/Length {Jpeg.Length}", Text(pdf), StringComparison.Ordinal);
    }

    [Fact]
    public void PolishLettersInTheTitle_AreKept()
    {
        byte[] pdf = ImagePdfWriter.Write([new PdfImagePage(Jpeg, 10, 10)], "Zażółć gęślą");

        string hex = Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes("Zażółć gęślą"));
        Assert.Contains("/Title <FEFF" + hex + ">", Text(pdf), StringComparison.Ordinal);
    }

    [Fact]
    public void NoPages_OrAnEmptyPicture_AreRejectedInPolish()
    {
        Assert.Contains("co najmniej jedną", Assert.Throws<ArgumentException>(() => ImagePdfWriter.Write([], "T")).Message, StringComparison.Ordinal);
        Assert.Contains("pustym obrazem", Assert.Throws<ArgumentException>(() => ImagePdfWriter.Write([new PdfImagePage([], 1, 1)], "T")).Message, StringComparison.Ordinal);
    }
}
