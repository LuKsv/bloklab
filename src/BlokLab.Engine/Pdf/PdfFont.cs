// Biblioteka kodowania tekstu.
using System.Text;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>A TrueType font used in a <see cref="PdfDocument"/>: remembers which glyphs were drawn so that only they are embedded.</summary>
// Czcionka użyta w PDF: plik TrueType, nazwa zasobu i użyte znaki.
public sealed class PdfFont
{
    private readonly SortedDictionary<int, int> _used = [];   // glyph -> first code point drawn with it

    // Konstruktor dla dokumentu.
    internal PdfFont(TrueTypeFont font, string resourceName, string baseName)
    {
        // Zapamiętujemy plik czcionki.
        Font = font;
        // Zapamiętujemy nazwę zasobu.
        ResourceName = resourceName;
        // Zapamiętujemy nazwę.
        BaseName = baseName;
    }

    /// <summary>The font file.</summary>
    // Plik czcionki.
    public TrueTypeFont Font { get; }

    // Nazwa zasobu na stronie (F1, F2, …).
    internal string ResourceName { get; }

    // Nazwa czcionki w pliku.
    internal string BaseName { get; }

    // Użyte znaki (numer → kod Unicode).
    internal IReadOnlyDictionary<int, int> UsedGlyphs => _used;

    /// <summary>The width of a text at a size in points.</summary>
    // Szerokość tekstu w punktach.
    public double Measure(string text, double size) => Font.Measure(text, size);

    // The text as hexadecimal glyph numbers (2 bytes each), remembering the glyphs.
    internal string Encode(string text)
    {
        // Zapis szesnastkowy.
        var hex = new StringBuilder("<");
        // Każdy znak.
        foreach (Rune rune in text.EnumerateRunes())
        {
            // Numer znaku w czcionce.
            int glyph = Font.GlyphIndex(rune.Value);
            // Zapamiętujemy użyty znak.
            _used.TryAdd(glyph, rune.Value);
            // Numer jako 4 cyfry szesnastkowe.
            hex.Append(glyph.ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
        }

        // Zamykamy zapis.
        return hex.Append('>').ToString();
    }
}
