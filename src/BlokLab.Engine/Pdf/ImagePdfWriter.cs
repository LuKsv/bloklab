using System.Globalization;
using System.Text;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// A small PDF writer for pages that are pictures: every page is one JPEG drawn over the whole page (A4 by default).
/// It needs no package and no printer driver. The title is stored as a Unicode string, so Polish letters are kept.
/// </summary>
public static class ImagePdfWriter
{
    /// <summary>Width of an A4 page in PDF points (1/72 inch).</summary>
    public const double A4Width = 595.28;

    /// <summary>Height of an A4 page in PDF points.</summary>
    public const double A4Height = 841.89;

    /// <summary>The bytes of the PDF file with one page per picture.</summary>
    /// <exception cref="ArgumentException">There are no pages, or a picture is empty.</exception>
    public static byte[] Write(IReadOnlyList<PdfImagePage> pages, string title, double pageWidth = A4Width, double pageHeight = A4Height)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(title);
        if (pages.Count == 0)
        {
            throw new ArgumentException("PDF musi mieć co najmniej jedną stronę.", nameof(pages));
        }

        if (pages.Any(page => page.Jpeg.Length == 0 || page.PixelWidth < 1 || page.PixelHeight < 1))
        {
            throw new ArgumentException("Strona PDF nie może być pustym obrazem.", nameof(pages));
        }

        using var output = new MemoryStream();
        List<long> offsets = [];

        void Begin(int number)
        {
            offsets.Add(output.Position);
            WriteAscii(output, $"{number} 0 obj\n");
        }

        WriteAscii(output, "%PDF-1.4\n");
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);

        // Objects: 1 catalog, 2 pages, 3 info, then for page i: 4+3i page, 5+3i contents, 6+3i image.
        Begin(1);
        WriteAscii(output, "<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin(2);
        string kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(index => $"{4 + (3 * index)} 0 R"));
        WriteAscii(output, $"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>\nendobj\n");
        Begin(3);
        WriteAscii(output, $"<< /Title {UnicodeString(title)} /Producer {UnicodeString("BlokLab")} >>\nendobj\n");

        string width = Number(pageWidth);
        string height = Number(pageHeight);
        for (int index = 0; index < pages.Count; index++)
        {
            int page = 4 + (3 * index);
            Begin(page);
            WriteAscii(output, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {width} {height}] /Resources << /XObject << /Im0 {page + 2} 0 R >> >> /Contents {page + 1} 0 R >>\nendobj\n");
            string content = $"q {width} 0 0 {height} 0 0 cm /Im0 Do Q";
            Begin(page + 1);
            WriteAscii(output, $"<< /Length {content.Length} >>\nstream\n{content}\nendstream\nendobj\n");
            PdfImagePage picture = pages[index];
            Begin(page + 2);
            WriteAscii(output, $"<< /Type /XObject /Subtype /Image /Width {picture.PixelWidth} /Height {picture.PixelHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {picture.Jpeg.Length} >>\nstream\n");
            output.Write(picture.Jpeg);
            WriteAscii(output, "\nendstream\nendobj\n");
        }

        long xref = output.Position;
        int count = offsets.Count + 1;
        WriteAscii(output, $"xref\n0 {count}\n0000000000 65535 f \n");
        foreach (long offset in offsets)
        {
            WriteAscii(output, offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        WriteAscii(output, $"trailer\n<< /Size {count} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    // A PDF text string with any Unicode letters: UTF-16BE with a byte order mark, as hexadecimal.
    private static string UnicodeString(string text) =>
        "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(text)) + ">";

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static void WriteAscii(Stream stream, string text) => stream.Write(Encoding.ASCII.GetBytes(text));
}
