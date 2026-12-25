// Biblioteki: formatowanie liczb i kodowanie tekstu.
using System.Globalization;
using System.Text;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// A small PDF writer for pages that are pictures: every page is one JPEG drawn over the whole page (A4 by default).
/// It needs no package and no printer driver. The title is stored as a Unicode string, so Polish letters are kept.
/// </summary>
// Zapisuje PDF ze stron-obrazów JPEG (np. zrzuty rozwiązania).
public static class ImagePdfWriter
{
    /// <summary>Width of an A4 page in PDF points (1/72 inch).</summary>
    // Szerokość A4 w punktach.
    public const double A4Width = 595.28;

    /// <summary>Height of an A4 page in PDF points.</summary>
    // Wysokość A4 w punktach.
    public const double A4Height = 841.89;

    /// <summary>The bytes of the PDF file with one page per picture.</summary>
    /// <exception cref="ArgumentException">There are no pages, or a picture is empty.</exception>
    // Składa plik PDF z obrazów stron.
    public static byte[] Write(IReadOnlyList<PdfImagePage> pages, string title, double pageWidth = A4Width, double pageHeight = A4Height)
    {
        // Strony muszą być podane.
        ArgumentNullException.ThrowIfNull(pages);
        // Tytuł musi być podany.
        ArgumentNullException.ThrowIfNull(title);
        // Co najmniej jedna strona.
        if (pages.Count == 0)
        {
            // Błąd: brak stron.
            throw new ArgumentException("PDF musi mieć co najmniej jedną stronę.", nameof(pages));
        }

        // Każda strona musi mieć obraz.
        if (pages.Any(page => page.Jpeg.Length == 0 || page.PixelWidth < 1 || page.PixelHeight < 1))
        {
            // Błąd: pusty obraz.
            throw new ArgumentException("Strona PDF nie może być pustym obrazem.", nameof(pages));
        }

        // Bufor pliku.
        using var output = new MemoryStream();
        // Położenia obiektów w pliku (do tablicy xref).
        List<long> offsets = [];

        // Zaczyna obiekt PDF o numerze.
        void Begin(int number)
        {
            // Zapamiętujemy położenie obiektu.
            offsets.Add(output.Position);
            // Nagłówek obiektu.
            WriteAscii(output, $"{number} 0 obj\n");
        }

        // Nagłówek pliku PDF.
        WriteAscii(output, "%PDF-1.4\n");
        // Bajty binarne: znak, że plik nie jest tekstowy.
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);

        // Objects: 1 catalog, 2 pages, 3 info, then for page i: 4+3i page, 5+3i contents, 6+3i image.
        Begin(1);
        // Katalog dokumentu.
        WriteAscii(output, "<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        // Obiekt 2: drzewo stron.
        Begin(2);
        // Odwołania do stron.
        string kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(index => $"{4 + (3 * index)} 0 R"));
        // Lista stron.
        WriteAscii(output, $"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>\nendobj\n");
        // Obiekt 3: informacje.
        Begin(3);
        // Tytuł i program.
        WriteAscii(output, $"<< /Title {UnicodeString(title)} /Producer {UnicodeString("BlokLab")} >>\nendobj\n");

        // Szerokość strony jako tekst.
        string width = Number(pageWidth);
        // Wysokość strony jako tekst.
        string height = Number(pageHeight);
        // Dla każdej strony.
        for (int index = 0; index < pages.Count; index++)
        {
            // Numer obiektu strony.
            int page = 4 + (3 * index);
            // Obiekt strony.
            Begin(page);
            // Strona z rozmiarem, zasobami (obraz) i treścią.
            WriteAscii(output, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {width} {height}] /Resources << /XObject << /Im0 {page + 2} 0 R >> >> /Contents {page + 1} 0 R >>\nendobj\n");
            // Treść: obraz na całą stronę.
            string content = $"q {width} 0 0 {height} 0 0 cm /Im0 Do Q";
            // Obiekt treści.
            Begin(page + 1);
            // Strumień treści.
            WriteAscii(output, $"<< /Length {content.Length} >>\nstream\n{content}\nendstream\nendobj\n");
            // Obraz strony.
            PdfImagePage picture = pages[index];
            // Obiekt obrazu.
            Begin(page + 2);
            // Nagłówek obrazu JPEG.
            WriteAscii(output, $"<< /Type /XObject /Subtype /Image /Width {picture.PixelWidth} /Height {picture.PixelHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {picture.Jpeg.Length} >>\nstream\n");
            // Bajty JPEG.
            output.Write(picture.Jpeg);
            // Koniec strumienia obrazu.
            WriteAscii(output, "\nendstream\nendobj\n");
        }

        // Położenie tablicy xref.
        long xref = output.Position;
        // Liczba obiektów z zerowym.
        int count = offsets.Count + 1;
        // Początek tablicy xref.
        WriteAscii(output, $"xref\n0 {count}\n0000000000 65535 f \n");
        // Dla każdego obiektu.
        foreach (long offset in offsets)
        {
            // Wpis z położeniem.
            WriteAscii(output, offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        // Stopka pliku.
        WriteAscii(output, $"trailer\n<< /Size {count} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        // Bajty PDF.
        return output.ToArray();
    }

    // A PDF text string with any Unicode letters: UTF-16BE with a byte order mark, as hexadecimal.
    private static string UnicodeString(string text) =>
        "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(text)) + ">";

    // Liczba z najwyżej dwoma miejscami po kropce.
    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // Zapis tekstu ASCII do strumienia.
    private static void WriteAscii(Stream stream, string text) => stream.Write(Encoding.ASCII.GetBytes(text));
}
