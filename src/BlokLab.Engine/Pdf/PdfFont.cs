using System.Text;

namespace BlokLab.Engine.Pdf;

/// <summary>A TrueType font used in a <see cref="PdfDocument"/>: remembers which glyphs were drawn so that only they are embedded.</summary>
public sealed class PdfFont
{
    private readonly SortedDictionary<int, int> _used = [];   // glyph -> first code point drawn with it

    internal PdfFont(TrueTypeFont font, string resourceName, string baseName)
    {
        Font = font;
        ResourceName = resourceName;
        BaseName = baseName;
    }

    /// <summary>The font file.</summary>
    public TrueTypeFont Font { get; }

    internal string ResourceName { get; }

    internal string BaseName { get; }

    internal IReadOnlyDictionary<int, int> UsedGlyphs => _used;

    /// <summary>The width of a text at a size in points.</summary>
    public double Measure(string text, double size) => Font.Measure(text, size);

    // The text as hexadecimal glyph numbers (2 bytes each), remembering the glyphs.
    internal string Encode(string text)
    {
        var hex = new StringBuilder("<");
        foreach (Rune rune in text.EnumerateRunes())
        {
            int glyph = Font.GlyphIndex(rune.Value);
            _used.TryAdd(glyph, rune.Value);
            hex.Append(glyph.ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
        }

        return hex.Append('>').ToString();
    }
}
