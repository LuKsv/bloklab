// Biblioteki: formatowanie liczb, kompresja i kodowanie tekstu.
using System.Globalization;
using System.IO.Compression;
using System.Text;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// A PDF file made of vector pages: lines, curves, fills and real text in an embedded TrueType font (any Unicode letters, such as the Polish ones).
/// No package or printer driver is needed. Add fonts and pages, draw on the pages, then take <see cref="ToBytes"/>.
/// </summary>
// Dokument PDF pisany bez bibliotek: czcionki, strony i zapis do bajtów.
public sealed class PdfDocument
{
    /// <summary>Width of an A4 page in points.</summary>
    // Szerokość A4 w punktach.
    public const double A4Width = 595.28;

    /// <summary>Height of an A4 page in points.</summary>
    // Wysokość A4 w punktach.
    public const double A4Height = 841.89;

    // Czcionki dokumentu.
    private readonly List<PdfFont> _fonts = [];
    // Strony dokumentu.
    private readonly List<PdfPage> _pages = [];

    /// <summary>A document with a title shown by PDF readers.</summary>
    // Tworzy dokument z tytułem.
    public PdfDocument(string title)
    {
        // Tytuł musi być podany.
        ArgumentNullException.ThrowIfNull(title);
        // Zapamiętujemy tytuł.
        Title = title;
    }

    /// <summary>The title.</summary>
    // Tytuł dokumentu.
    public string Title { get; }

    /// <summary>The pages in order.</summary>
    // Strony (tylko do odczytu).
    public IReadOnlyList<PdfPage> Pages => _pages;

    /// <summary>Makes a font of the document from a font file; <paramref name="baseName"/> is the name stored in the file (letters and digits only).</summary>
    // Dodaje czcionkę TrueType (osadzaną w pliku).
    public PdfFont AddFont(TrueTypeFont font, string baseName)
    {
        // Czcionka musi być podana.
        ArgumentNullException.ThrowIfNull(font);
        // Nazwa musi być podana.
        ArgumentNullException.ThrowIfNull(baseName);
        // Czcionka z nazwą zasobu F1, F2, … i nazwą ASCII.
        var pdfFont = new PdfFont(font, $"F{_fonts.Count + 1}", new string([.. baseName.Where(char.IsAsciiLetterOrDigit)]));
        // Dodajemy do listy.
        _fonts.Add(pdfFont);
        // Zwracamy ją.
        return pdfFont;
    }

    /// <summary>Adds an empty page (A4 by default) and returns it for drawing.</summary>
    // Dodaje nową stronę.
    public PdfPage AddPage(double width = A4Width, double height = A4Height)
    {
        // Strona o rozmiarze.
        var page = new PdfPage(width, height);
        // Dodajemy do listy.
        _pages.Add(page);
        // Zwracamy ją.
        return page;
    }

    /// <summary>The bytes of the file.</summary>
    /// <exception cref="InvalidOperationException">There are no pages.</exception>
    // Zapisuje cały dokument do bajtów PDF.
    public byte[] ToBytes()
    {
        // Co najmniej jedna strona.
        if (_pages.Count == 0)
        {
            // Błąd: brak stron.
            throw new InvalidOperationException("PDF musi mieć co najmniej jedną stronę.");
        }

        // Bufor pliku.
        using var output = new MemoryStream();
        // Położenia obiektów (do tablicy xref).
        List<long> offsets = [];
        // Numer następnego obiektu.
        int next = 1;

        // Object numbers: 1 catalog, 2 page tree, 3 info, then 5 per font, then 2 per page.
        int fontBase = 4;
        // Pierwszy numer obiektu strony.
        int pageBase = fontBase + (_fonts.Count * 5);

        // Zaczyna obiekt o numerze (luki wypełnia zerami).
        void Begin(int number)
        {
            // Uzupełniamy brakujące położenia.
            while (offsets.Count < number - 1)
            {
                // Zero.
                offsets.Add(0);
            }

            // Położenie obiektu.
            offsets.Add(output.Position);
            // Nagłówek obiektu.
            Ascii(output, $"{number} 0 obj\n");
        }

        // Zapisuje obiekt-strumień (skompresowany albo nie).
        void Stream(int number, string dictionary, byte[] bytes, bool compress, string extra = "")
        {
            // Treść po kompresji albo bez.
            byte[] body = compress ? Deflate(bytes) : bytes;
            // Nagłówek obiektu.
            Begin(number);
            // Słownik strumienia z długością.
            Ascii(output, $"<< {dictionary}{(compress ? " /Filter /FlateDecode" : "")} {extra} /Length {body.Length} >>\nstream\n");
            // Treść.
            output.Write(body);
            // Koniec strumienia.
            Ascii(output, "\nendstream\nendobj\n");
        }

        // Nagłówek pliku PDF.
        Ascii(output, "%PDF-1.4\n");
        // Bajty binarne: znak, że plik nie jest tekstowy.
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);
        // Obiekt 1: katalog.
        Begin(next++);
        // Katalog dokumentu.
        Ascii(output, "<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        // Obiekt 2: drzewo stron.
        Begin(next++);
        // Odwołania do stron.
        string kids = string.Join(" ", Enumerable.Range(0, _pages.Count).Select(i => $"{pageBase + (2 * i)} 0 R"));
        // Lista stron.
        Ascii(output, $"<< /Type /Pages /Kids [{kids}] /Count {_pages.Count} >>\nendobj\n");
        // Obiekt 3: informacje.
        Begin(next++);
        // Tytuł i program.
        Ascii(output, $"<< /Title {Unicode(Title)} /Producer {Unicode("BlokLab")} >>\nendobj\n");

        // Każda czcionka.
        for (int index = 0; index < _fonts.Count; index++)
        {
            // Pięć obiektów czcionki.
            WriteFont(_fonts[index], fontBase + (index * 5), Begin, Stream, output);
        }

        // Każda strona.
        for (int index = 0; index < _pages.Count; index++)
        {
            // Strona.
            PdfPage page = _pages[index];
            // Numer obiektu strony.
            int number = pageBase + (2 * index);
            // Czcionki użyte na stronie (posortowane).
            string fonts = string.Join(" ", page.Fonts.OrderBy(font => font.ResourceName, StringComparer.Ordinal).Select(font => $"/{font.ResourceName} {fontBase + (_fonts.IndexOf(font) * 5)} 0 R"));
            // Obiekt strony.
            Begin(number);
            // Strona z rozmiarem, czcionkami i treścią.
            Ascii(output, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PdfPage.N(page.Width)} {PdfPage.N(page.Height)}] /Resources << /Font << {fonts} >> >> /Contents {number + 1} 0 R >>\nendobj\n");
            // Treść strony skompresowana.
            Stream(number + 1, string.Empty, Encoding.ASCII.GetBytes(page.Content), compress: true);
        }

        // Położenie tablicy xref.
        long xref = output.Position;
        // Liczba obiektów z zerowym.
        int count = offsets.Count + 1;
        // Początek tablicy xref.
        Ascii(output, $"xref\n0 {count}\n0000000000 65535 f \n");
        // Dla każdego obiektu.
        foreach (long offset in offsets)
        {
            // Wpis z położeniem.
            Ascii(output, offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        // Stopka pliku.
        Ascii(output, $"trailer\n<< /Size {count} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        // Bajty PDF.
        return output.ToArray();
    }

    // Five objects: the Type0 font, the CID font, the descriptor, the font file and the ToUnicode map.
    private static void WriteFont(PdfFont font, int first, Action<int> begin, Action<int, string, byte[], bool, string> stream, MemoryStream output)
    {
        // Plik czcionki.
        TrueTypeFont file = font.Font;
        // Nazwa podzbioru czcionki.
        string tag = $"{SubsetTag(font)}+{font.BaseName}";
        // Obiekt czcionki Type0.
        begin(first);
        // Słownik czcionki Type0.
        Ascii(output, $"<< /Type /Font /Subtype /Type0 /BaseFont /{tag} /Encoding /Identity-H /DescendantFonts [{first + 1} 0 R] /ToUnicode {first + 4} 0 R >>\nendobj\n");

        // Szerokości użytych znaków.
        string widths = string.Concat(font.UsedGlyphs.Keys.Select(glyph => $"{glyph} [{Scale(file.AdvanceWidth(glyph), file)}] "));
        // Obiekt czcionki CID.
        begin(first + 1);
        // Słownik czcionki CID z szerokościami.
        Ascii(output, $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{tag} /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor {first + 2} 0 R /DW 1000 /W [{widths}] /CIDToGIDMap /Identity >>\nendobj\n");

        // Prostokąt obejmujący znaki.
        (int left, int bottom, int right, int top) = file.BoundingBox;
        // Obiekt opisu czcionki.
        begin(first + 2);
        // Opis czcionki.
        Ascii(output, $"<< /Type /FontDescriptor /FontName /{tag} /Flags 4 /FontBBox [{Scale(left, file)} {Scale(bottom, file)} {Scale(right, file)} {Scale(top, file)}] /ItalicAngle 0 /Ascent {Scale(file.Ascent, file)} /Descent {Scale(file.Descent, file)} /CapHeight {Scale(file.Ascent, file)} /StemV 80 /FontFile2 {first + 3} 0 R >>\nendobj\n");

        // Podzbiór czcionki tylko z użytymi znakami.
        byte[] subset = file.Subset(font.UsedGlyphs.Keys);
        // Strumień z plikiem czcionki.
        stream(first + 3, string.Empty, subset, true, $"/Length1 {subset.Length}");

        // Mapa znaków do Unicode (do kopiowania tekstu z PDF).
        var map = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
        // Wpisy w paczkach po 100.
        foreach (KeyValuePair<int, int>[] chunk in font.UsedGlyphs.Where(pair => pair.Key != 0).Chunk(100))
        {
            // Liczba wpisów.
            map.Append(chunk.Length.ToString(CultureInfo.InvariantCulture)).Append(" beginbfchar\n");
            // Każdy znak.
            foreach ((int glyph, int codePoint) in chunk)
            {
                // Kod Unicode jako UTF-16 szesnastkowo.
                string utf16 = Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(char.ConvertFromUtf32(codePoint)));
                // Wpis: numer znaku → kod.
                map.Append('<').Append(glyph.ToString("X4", CultureInfo.InvariantCulture)).Append("> <").Append(utf16).Append(">\n");
            }

            // Koniec paczki.
            map.Append("endbfchar\n");
        }

        // Koniec mapy.
        map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
        // Strumień z mapą.
        stream(first + 4, string.Empty, Encoding.ASCII.GetBytes(map.ToString()), true, string.Empty);
    }

    // Jednostki czcionki na tysięczne części punktu.
    private static int Scale(int units, TrueTypeFont font) => (int)Math.Round(units * 1000d / font.UnitsPerEm);

    // Six capital letters taken from the used glyphs: the PDF rule for the name of a subset font.
    private static string SubsetTag(PdfFont font)
    {
        // Skrót z numerów znaków.
        int hash = font.UsedGlyphs.Keys.Aggregate(17, (value, glyph) => unchecked((value * 31) + glyph));
        // Sześć liter.
        char[] tag = new char[6];
        // Każda litera.
        for (int i = 0; i < 6; i++)
        {
            // Litera z skrótu.
            tag[i] = (char)('A' + (int)((uint)hash % 26));
            // Następna wartość skrótu.
            hash = unchecked((hash * 1103515245) + 12345);
        }

        // Nazwa podzbioru.
        return new string(tag);
    }

    // Kompresja zlib (FlateDecode).
    private static byte[] Deflate(byte[] bytes)
    {
        // Bufor wyniku.
        using var buffer = new MemoryStream();
        // Strumień kompresji.
        using (var zlib = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
        {
            // Kompresujemy.
            zlib.Write(bytes);
        }

        // Bajty skompresowane.
        return buffer.ToArray();
    }

    // Tekst PDF w UTF-16BE szesnastkowo.
    private static string Unicode(string text) => "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(text)) + ">";

    // Zapis tekstu ASCII.
    private static void Ascii(Stream stream, string text) => stream.Write(Encoding.ASCII.GetBytes(text));
}
