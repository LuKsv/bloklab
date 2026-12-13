using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// A PDF file made of vector pages: lines, curves, fills and real text in an embedded TrueType font (any Unicode letters, such as the Polish ones).
/// No package or printer driver is needed. Add fonts and pages, draw on the pages, then take <see cref="ToBytes"/>.
/// </summary>
public sealed class PdfDocument
{
    /// <summary>Width of an A4 page in points.</summary>
    public const double A4Width = 595.28;

    /// <summary>Height of an A4 page in points.</summary>
    public const double A4Height = 841.89;

    private readonly List<PdfFont> _fonts = [];
    private readonly List<PdfPage> _pages = [];

    /// <summary>A document with a title shown by PDF readers.</summary>
    public PdfDocument(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        Title = title;
    }

    /// <summary>The title.</summary>
    public string Title { get; }

    /// <summary>The pages in order.</summary>
    public IReadOnlyList<PdfPage> Pages => _pages;

    /// <summary>Makes a font of the document from a font file; <paramref name="baseName"/> is the name stored in the file (letters and digits only).</summary>
    public PdfFont AddFont(TrueTypeFont font, string baseName)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(baseName);
        var pdfFont = new PdfFont(font, $"F{_fonts.Count + 1}", new string([.. baseName.Where(char.IsAsciiLetterOrDigit)]));
        _fonts.Add(pdfFont);
        return pdfFont;
    }

    /// <summary>Adds an empty page (A4 by default) and returns it for drawing.</summary>
    public PdfPage AddPage(double width = A4Width, double height = A4Height)
    {
        var page = new PdfPage(width, height);
        _pages.Add(page);
        return page;
    }

    /// <summary>The bytes of the file.</summary>
    /// <exception cref="InvalidOperationException">There are no pages.</exception>
    public byte[] ToBytes()
    {
        if (_pages.Count == 0)
        {
            throw new InvalidOperationException("PDF musi mieć co najmniej jedną stronę.");
        }

        using var output = new MemoryStream();
        List<long> offsets = [];
        int next = 1;

        // Object numbers: 1 catalog, 2 page tree, 3 info, then 5 per font, then 2 per page.
        int fontBase = 4;
        int pageBase = fontBase + (_fonts.Count * 5);

        void Begin(int number)
        {
            while (offsets.Count < number - 1)
            {
                offsets.Add(0);
            }

            offsets.Add(output.Position);
            Ascii(output, $"{number} 0 obj\n");
        }

        void Stream(int number, string dictionary, byte[] bytes, bool compress, string extra = "")
        {
            byte[] body = compress ? Deflate(bytes) : bytes;
            Begin(number);
            Ascii(output, $"<< {dictionary}{(compress ? " /Filter /FlateDecode" : "")} {extra} /Length {body.Length} >>\nstream\n");
            output.Write(body);
            Ascii(output, "\nendstream\nendobj\n");
        }

        Ascii(output, "%PDF-1.4\n");
        output.Write([0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A]);
        Begin(next++);
        Ascii(output, "<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin(next++);
        string kids = string.Join(" ", Enumerable.Range(0, _pages.Count).Select(i => $"{pageBase + (2 * i)} 0 R"));
        Ascii(output, $"<< /Type /Pages /Kids [{kids}] /Count {_pages.Count} >>\nendobj\n");
        Begin(next++);
        Ascii(output, $"<< /Title {Unicode(Title)} /Producer {Unicode("BlokLab")} >>\nendobj\n");

        for (int index = 0; index < _fonts.Count; index++)
        {
            WriteFont(_fonts[index], fontBase + (index * 5), Begin, Stream, output);
        }

        for (int index = 0; index < _pages.Count; index++)
        {
            PdfPage page = _pages[index];
            int number = pageBase + (2 * index);
            string fonts = string.Join(" ", page.Fonts.OrderBy(font => font.ResourceName, StringComparer.Ordinal).Select(font => $"/{font.ResourceName} {fontBase + (_fonts.IndexOf(font) * 5)} 0 R"));
            Begin(number);
            Ascii(output, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PdfPage.N(page.Width)} {PdfPage.N(page.Height)}] /Resources << /Font << {fonts} >> >> /Contents {number + 1} 0 R >>\nendobj\n");
            Stream(number + 1, string.Empty, Encoding.ASCII.GetBytes(page.Content), compress: true);
        }

        long xref = output.Position;
        int count = offsets.Count + 1;
        Ascii(output, $"xref\n0 {count}\n0000000000 65535 f \n");
        foreach (long offset in offsets)
        {
            Ascii(output, offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        Ascii(output, $"trailer\n<< /Size {count} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    // Five objects: the Type0 font, the CID font, the descriptor, the font file and the ToUnicode map.
    private static void WriteFont(PdfFont font, int first, Action<int> begin, Action<int, string, byte[], bool, string> stream, MemoryStream output)
    {
        TrueTypeFont file = font.Font;
        string tag = $"{SubsetTag(font)}+{font.BaseName}";
        begin(first);
        Ascii(output, $"<< /Type /Font /Subtype /Type0 /BaseFont /{tag} /Encoding /Identity-H /DescendantFonts [{first + 1} 0 R] /ToUnicode {first + 4} 0 R >>\nendobj\n");

        string widths = string.Concat(font.UsedGlyphs.Keys.Select(glyph => $"{glyph} [{Scale(file.AdvanceWidth(glyph), file)}] "));
        begin(first + 1);
        Ascii(output, $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{tag} /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor {first + 2} 0 R /DW 1000 /W [{widths}] /CIDToGIDMap /Identity >>\nendobj\n");

        (int left, int bottom, int right, int top) = file.BoundingBox;
        begin(first + 2);
        Ascii(output, $"<< /Type /FontDescriptor /FontName /{tag} /Flags 4 /FontBBox [{Scale(left, file)} {Scale(bottom, file)} {Scale(right, file)} {Scale(top, file)}] /ItalicAngle 0 /Ascent {Scale(file.Ascent, file)} /Descent {Scale(file.Descent, file)} /CapHeight {Scale(file.Ascent, file)} /StemV 80 /FontFile2 {first + 3} 0 R >>\nendobj\n");

        byte[] subset = file.Subset(font.UsedGlyphs.Keys);
        stream(first + 3, string.Empty, subset, true, $"/Length1 {subset.Length}");

        var map = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
        foreach (KeyValuePair<int, int>[] chunk in font.UsedGlyphs.Where(pair => pair.Key != 0).Chunk(100))
        {
            map.Append(chunk.Length.ToString(CultureInfo.InvariantCulture)).Append(" beginbfchar\n");
            foreach ((int glyph, int codePoint) in chunk)
            {
                string utf16 = Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(char.ConvertFromUtf32(codePoint)));
                map.Append('<').Append(glyph.ToString("X4", CultureInfo.InvariantCulture)).Append("> <").Append(utf16).Append(">\n");
            }

            map.Append("endbfchar\n");
        }

        map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");
        stream(first + 4, string.Empty, Encoding.ASCII.GetBytes(map.ToString()), true, string.Empty);
    }

    private static int Scale(int units, TrueTypeFont font) => (int)Math.Round(units * 1000d / font.UnitsPerEm);

    // Six capital letters taken from the used glyphs: the PDF rule for the name of a subset font.
    private static string SubsetTag(PdfFont font)
    {
        int hash = font.UsedGlyphs.Keys.Aggregate(17, (value, glyph) => unchecked((value * 31) + glyph));
        char[] tag = new char[6];
        for (int i = 0; i < 6; i++)
        {
            tag[i] = (char)('A' + (int)((uint)hash % 26));
            hash = unchecked((hash * 1103515245) + 12345);
        }

        return new string(tag);
    }

    private static byte[] Deflate(byte[] bytes)
    {
        using var buffer = new MemoryStream();
        using (var zlib = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(bytes);
        }

        return buffer.ToArray();
    }

    private static string Unicode(string text) => "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(text)) + ">";

    private static void Ascii(Stream stream, string text) => stream.Write(Encoding.ASCII.GetBytes(text));
}
