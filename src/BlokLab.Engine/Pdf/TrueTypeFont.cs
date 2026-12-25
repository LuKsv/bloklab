// Biblioteki: odczyt liczb binarnych i kodowanie tekstu.
using System.Buffers.Binary;
using System.Text;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// A TrueType font read from its file bytes: the widths of letters, the letter → glyph table and a copy with only the glyphs that
/// are used (to embed in a PDF). Only the plain `glyf` outlines are supported (no CFF/OpenType-PostScript fonts).
/// </summary>
// Czytnik czcionki TrueType: tablice, szerokości znaków i podzbiór do osadzenia w PDF.
public sealed class TrueTypeFont
{
    // Bajty pliku.
    private readonly byte[] _data;
    // Tablice pliku (nazwa → położenie i długość).
    private readonly Dictionary<string, (int Offset, int Length)> _tables = [];
    // Liczba szerokości w tablicy hmtx.
    private readonly int _numHMetrics;
    // Położenie tablicy znaków.
    private readonly int _cmapOffset;
    // Format tablicy znaków.
    private readonly int _cmapFormat;
    // Format tablicy loca.
    private readonly int _locaFormat;

    /// <summary>Reads a font; fails with <see cref="ArgumentException"/> (in Polish) when it is not a usable TrueType file.</summary>
    // Czyta czcionkę z bajtów.
    public TrueTypeFont(byte[] data)
    {
        // Bajty muszą być podane.
        ArgumentNullException.ThrowIfNull(data);
        // Zapamiętujemy bajty.
        _data = data;
        // Sprawdzamy podpis pliku TrueType.
        if (data.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(data) is not (0x00010000 or 0x74727565))
        {
            // Błąd: to nie TrueType.
            throw new ArgumentException("To nie jest czcionka TrueType (.ttf).", nameof(data));
        }

        // Liczba tablic.
        int count = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4));
        // Każda tablica.
        for (int i = 0; i < count; i++)
        {
            // Położenie wpisu w spisie.
            int entry = 12 + (i * 16);
            // Nazwa tablicy.
            string tag = Encoding.ASCII.GetString(data, entry, 4);
            // Położenie i długość tablicy.
            _tables[tag] = (checked((int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(entry + 8))), checked((int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(entry + 12))));
        }

        // Tablice wymagane.
        foreach (string required in new[] { "head", "hhea", "maxp", "hmtx", "loca", "glyf" })
        {
            // Brak tablicy.
            if (!_tables.ContainsKey(required))
            {
                // Błąd z nazwą tablicy.
                throw new ArgumentException($"W czcionce brakuje tablicy „{required}”.", nameof(data));
            }
        }

        // Tablica head.
        int head = _tables["head"].Offset;
        // Jednostki na em.
        UnitsPerEm = U16(head + 18);
        // Format loca.
        _locaFormat = S16(head + 50);
        // Prostokąt obejmujący znaki.
        BoundingBox = (S16(head + 36), S16(head + 38), S16(head + 40), S16(head + 42));
        // Tablica hhea.
        int hhea = _tables["hhea"].Offset;
        // Wysokość nad linią bazową.
        Ascent = S16(hhea + 4);
        // Głębokość pod linią bazową.
        Descent = S16(hhea + 6);
        // Liczba szerokości.
        _numHMetrics = U16(hhea + 34);
        // Liczba znaków.
        GlyphCount = U16(_tables["maxp"].Offset + 4);
        // Najlepsza tablica znaków (gdy jest).
        (_cmapOffset, _cmapFormat) = _tables.ContainsKey("cmap") ? FindCmap() : (-1, 0);
    }

    /// <summary>Font units in one em.</summary>
    // Jednostki na em.
    public int UnitsPerEm { get; }

    /// <summary>The height above the baseline, in font units.</summary>
    // Wysokość nad linią bazową.
    public int Ascent { get; }

    /// <summary>The depth under the baseline in font units (negative).</summary>
    // Głębokość pod linią bazową.
    public int Descent { get; }

    /// <summary>The number of glyphs.</summary>
    // Liczba znaków w czcionce.
    public int GlyphCount { get; }

    /// <summary>The box around all glyphs (left, bottom, right, top), in font units.</summary>
    // Prostokąt obejmujący znaki.
    public (int Left, int Bottom, int Right, int Top) BoundingBox { get; }

    /// <summary>The glyph of a letter; 0 (the "missing" glyph) when the font has none.</summary>
    // Numer znaku dla kodu Unicode (0, gdy go nie ma).
    public int GlyphIndex(int codePoint)
    {
        // Położenie tablicy znaków.
        int cmap = _cmapOffset;
        // Brak tablicy znaków.
        if (cmap < 0)
        {
            // Znak pusty.
            return 0;
        }

        // Format 12: grupy zakresów.
        if (_cmapFormat == 12)
        {
            // Liczba grup.
            int groups = (int)U32(cmap + 12);
            // Każda grupa.
            for (int i = 0; i < groups; i++)
            {
                // Położenie grupy.
                int g = cmap + 16 + (i * 12);
                // Początek zakresu.
                uint start = U32(g);
                // Koniec zakresu.
                uint end = U32(g + 4);
                // Kod w zakresie.
                if (codePoint >= start && codePoint <= end)
                {
                    // Numer znaku.
                    return (int)(U32(g + 8) + (uint)(codePoint - start));
                }
            }

            // Brak znaku.
            return 0;
        }

        // Format 4 obsługuje tylko kody do 0xFFFF.
        if (codePoint > 0xFFFF)
        {
            // Brak znaku.
            return 0;
        }

        // Liczba segmentów.
        int segCount = U16(cmap + 6) / 2;
        // Końce segmentów.
        int endCodes = cmap + 14;
        // Początki segmentów.
        int startCodes = endCodes + (segCount * 2) + 2;
        // Przesunięcia.
        int deltas = startCodes + (segCount * 2);
        // Odsyłacze zakresów.
        int rangeOffsets = deltas + (segCount * 2);
        // Każdy segment.
        for (int i = 0; i < segCount; i++)
        {
            // Kod za segmentem: dalej.
            if (codePoint > U16(endCodes + (i * 2)))
            {
                // Następny segment.
                continue;
            }

            // Początek segmentu.
            int start = U16(startCodes + (i * 2));
            // Kod przed segmentem: brak znaku.
            if (codePoint < start)
            {
                // Brak znaku.
                return 0;
            }

            // Przesunięcie.
            int delta = S16(deltas + (i * 2));
            // Odsyłacz.
            int range = U16(rangeOffsets + (i * 2));
            // Bez odsyłacza: kod plus przesunięcie.
            if (range == 0)
            {
                // Numer znaku.
                return (codePoint + delta) & 0xFFFF;
            }

            // Numer z tablicy odsyłaczy.
            int glyph = U16(rangeOffsets + (i * 2) + range + ((codePoint - start) * 2));
            // Numer z przesunięciem.
            return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
        }

        // Brak znaku.
        return 0;
    }

    /// <summary>The advance width of a glyph in font units.</summary>
    // Szerokość znaku w jednostkach czcionki.
    public int AdvanceWidth(int glyph)
    {
        // Znaki poza tablicą mają ostatnią szerokość.
        int index = Math.Clamp(glyph, 0, Math.Max(0, _numHMetrics - 1));
        // Szerokość z hmtx.
        return U16(_tables["hmtx"].Offset + (index * 4));
    }

    /// <summary>The width of a text at a size in points (the advances of its letters; no kerning).</summary>
    // Szerokość tekstu w punktach.
    public double Measure(string text, double size)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Suma jednostek.
        double units = 0;
        // Każdy znak.
        foreach (Rune rune in text.EnumerateRunes())
        {
            // Szerokość znaku.
            units += AdvanceWidth(GlyphIndex(rune.Value));
        }

        // Jednostki na punkty.
        return units * size / UnitsPerEm;
    }

    /// <summary>
    /// A font file that keeps the numbering of glyphs but holds the outlines of only <paramref name="glyphs"/> (and the glyphs they are built from);
    /// the other glyphs are empty. This is what is embedded in a PDF.
    /// </summary>
    // Podzbiór czcionki z użytymi znakami (i ich częściami).
    public byte[] Subset(IEnumerable<int> glyphs)
    {
        // Znaki muszą być podane.
        ArgumentNullException.ThrowIfNull(glyphs);
        // Znaki do zachowania (zawsze znak 0).
        HashSet<int> keep = [0];
        // Kolejka do odwiedzenia.
        Queue<int> queue = new(glyphs.Where(glyph => glyph >= 0 && glyph < GlyphCount));
        // Dopóki są znaki.
        while (queue.Count > 0)
        {
            // Następny znak.
            int glyph = queue.Dequeue();
            // Już odwiedzony.
            if (!keep.Add(glyph) && glyph != 0)
            {
                // Dalej.
                continue;
            }

            // Części znaku złożonego.
            foreach (int part in ComponentsOf(glyph))
            {
                // Nieodwiedzona część.
                if (!keep.Contains(part))
                {
                    // Do kolejki.
                    queue.Enqueue(part);
                }
            }
        }

        // Nowa tablica glyf.
        using var glyf = new MemoryStream();
        // Nowa tablica loca.
        byte[] loca = new byte[(GlyphCount + 1) * 4];
        // Każdy znak.
        for (int glyph = 0; glyph < GlyphCount; glyph++)
        {
            // Położenie znaku w nowej glyf.
            BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(glyph * 4), (uint)glyf.Length);
            // Zachowany znak.
            if (keep.Contains(glyph))
            {
                // Zakres znaku w starej glyf.
                (int offset, int length) = GlyphRange(glyph);
                // Kopiujemy kształt.
                glyf.Write(_data, _tables["glyf"].Offset + offset, length);
                // Wyrównanie do 4 bajtów.
                while (glyf.Length % 4 != 0)
                {
                    // Bajt zerowy.
                    glyf.WriteByte(0);
                }
            }
        }

        // Koniec ostatniego znaku.
        BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(GlyphCount * 4), (uint)glyf.Length);

        // Kopia tablicy head.
        byte[] head = Table("head");
        BinaryPrimitives.WriteUInt32BigEndian(head.AsSpan(8), 0);      // checksum adjustment
        BinaryPrimitives.WriteInt16BigEndian(head.AsSpan(50), 1);      // long loca
        // Tablice nowego pliku (posortowane).
        SortedDictionary<string, byte[]> tables = new(StringComparer.Ordinal)
        {
            // Nowa glyf.
            ["glyf"] = glyf.ToArray(),
            // Poprawiona head.
            ["head"] = head,
            // hhea bez zmian.
            ["hhea"] = Table("hhea"),
            // hmtx bez zmian.
            ["hmtx"] = Table("hmtx"),
            // Nowa loca.
            ["loca"] = loca,
            // maxp bez zmian.
            ["maxp"] = Table("maxp"),
        };
        // Plik czcionki.
        return BuildFile(tables);
    }

    // Kopia tablicy.
    private byte[] Table(string tag) => _data.AsSpan(_tables[tag].Offset, _tables[tag].Length).ToArray();

    // Offset (inside glyf) and length of the outline of a glyph; empty glyphs have length 0.
    private (int Offset, int Length) GlyphRange(int glyph)
    {
        // Położenie loca.
        int loca = _tables["loca"].Offset;
        // Początek.
        int start;
        // Koniec.
        int end;
        // Krótki format loca.
        if (_locaFormat == 0)
        {
            // Początek (razy 2).
            start = U16(loca + (glyph * 2)) * 2;
            // Koniec (razy 2).
            end = U16(loca + ((glyph + 1) * 2)) * 2;
        }
        // Długi format loca.
        else
        {
            // Początek.
            start = (int)U32(loca + (glyph * 4));
            // Koniec.
            end = (int)U32(loca + ((glyph + 1) * 4));
        }

        // Położenie i długość.
        return (start, Math.Max(0, end - start));
    }

    // The glyphs a composite glyph is made of (none for a simple glyph).
    private IEnumerable<int> ComponentsOf(int glyph)
    {
        // Zakres znaku.
        (int offset, int length) = GlyphRange(glyph);
        // Za krótki: bez części.
        if (length < 10)
        {
            // Koniec.
            yield break;
        }

        // Początek kształtu.
        int at = _tables["glyf"].Offset + offset;
        // Liczba konturów ≥ 0: znak prosty.
        if (S16(at) >= 0)
        {
            // Koniec.
            yield break;
        }

        // Za nagłówkiem.
        at += 10;
        // Kolejne części.
        while (true)
        {
            // Flagi części.
            int flags = U16(at);
            // Numer znaku części.
            yield return U16(at + 2);
            // Pomijamy argumenty (2 albo 4 bajty).
            at += 4 + ((flags & 0x1) != 0 ? 4 : 2);
            // Pomijamy skalę (0, 2, 4 albo 8 bajtów).
            at += (flags & 0x8) != 0 ? 2 : (flags & 0x40) != 0 ? 4 : (flags & 0x80) != 0 ? 8 : 0;
            // Brak flagi „więcej części”.
            if ((flags & 0x20) == 0)
            {
                // Koniec.
                yield break;
            }
        }
    }

    // Wybiera najlepszą tablicę znaków (Unicode, format 12 albo 4).
    private (int Offset, int Format) FindCmap()
    {
        // Położenie cmap.
        int cmap = _tables["cmap"].Offset;
        // Liczba podtablic.
        int count = U16(cmap + 2);
        // Najlepsza na razie.
        (int Offset, int Format, int Rank) best = (0, 0, -1);
        // Każda podtablica.
        for (int i = 0; i < count; i++)
        {
            // Platforma.
            int platform = U16(cmap + 4 + (i * 8));
            // Kodowanie.
            int encoding = U16(cmap + 6 + (i * 8));
            // Położenie podtablicy.
            int offset = cmap + (int)U32(cmap + 8 + (i * 8));
            // Format.
            int format = U16(offset);
            // Ranga: im wyższa, tym lepsza.
            int rank = (platform, encoding, format) switch
            {
                // Windows, pełny Unicode, format 12.
                (3, 10, 12) => 4,
                // Windows, BMP, format 4.
                (3, 1, 4) => 3,
                // Unicode, format 12.
                (0, _, 12) => 2,
                // Unicode, format 4.
                (0, _, 4) => 1,
                // Inne nieobsługiwane.
                _ => -1,
            };
            // Lepsza od dotychczasowej.
            if (rank > best.Rank)
            {
                // Zapamiętujemy.
                best = (offset, format, rank);
            }
        }

        // Najlepsza albo błąd.
        return best.Rank < 0 ? throw new ArgumentException("Czcionka nie ma tablicy znaków w obsługiwanym formacie.") : (best.Offset, best.Format);
    }

    // Składa plik TrueType z tablic.
    private static byte[] BuildFile(SortedDictionary<string, byte[]> tables)
    {
        // Liczba tablic.
        int count = tables.Count;
        // Pole entrySelector.
        int entrySelector = (int)Math.Floor(Math.Log2(count));
        // Pole searchRange.
        int searchRange = (1 << entrySelector) * 16;
        // Rozmiar nagłówka i spisu.
        int headerSize = 12 + (count * 16);
        // Bufor pliku.
        using var output = new MemoryStream();
        // Nagłówek 12 bajtów.
        Span<byte> header = stackalloc byte[12];
        // Wersja TrueType.
        BinaryPrimitives.WriteUInt32BigEndian(header, 0x00010000);
        // Liczba tablic.
        BinaryPrimitives.WriteUInt16BigEndian(header[4..], (ushort)count);
        // searchRange.
        BinaryPrimitives.WriteUInt16BigEndian(header[6..], (ushort)searchRange);
        // entrySelector.
        BinaryPrimitives.WriteUInt16BigEndian(header[8..], (ushort)entrySelector);
        // rangeShift.
        BinaryPrimitives.WriteUInt16BigEndian(header[10..], (ushort)((count * 16) - searchRange));
        // Zapisujemy nagłówek.
        output.Write(header);
        // Położenie pierwszej tablicy.
        int offset = headerSize;
        // Spis tablic.
        byte[] directory = new byte[count * 16];
        // Indeks wpisu.
        int index = 0;
        // Każda tablica.
        foreach ((string tag, byte[] bytes) in tables)
        {
            // Nazwa.
            Encoding.ASCII.GetBytes(tag, directory.AsSpan(index * 16));
            // Suma kontrolna.
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 4), Checksum(bytes));
            // Położenie.
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 8), (uint)offset);
            // Długość.
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 12), (uint)bytes.Length);
            // Następne położenie (wyrównane do 4).
            offset += (bytes.Length + 3) & ~3;
            // Następny wpis.
            index++;
        }

        // Zapisujemy spis.
        output.Write(directory);
        // Każda tablica.
        foreach (byte[] bytes in tables.Values)
        {
            // Bajty tablicy.
            output.Write(bytes);
            // Wyrównanie do 4 bajtów.
            for (int pad = bytes.Length; (pad & 3) != 0; pad++)
            {
                // Bajt zerowy.
                output.WriteByte(0);
            }
        }

        // Bajty pliku.
        return output.ToArray();
    }

    // Suma kontrolna: suma słów 32-bitowych.
    private static uint Checksum(byte[] bytes)
    {
        // Suma.
        uint sum = 0;
        // Co 4 bajty.
        for (int i = 0; i < bytes.Length; i += 4)
        {
            // Słowo.
            uint word = 0;
            // Cztery bajty.
            for (int j = 0; j < 4; j++)
            {
                // Doklejamy bajt (zero za końcem).
                word = (word << 8) | (i + j < bytes.Length ? bytes[i + j] : (byte)0);
            }

            // Dodajemy słowo.
            sum += word;
        }

        // Suma.
        return sum;
    }

    // Liczba 16-bitowa bez znaku.
    private int U16(int at) => BinaryPrimitives.ReadUInt16BigEndian(_data.AsSpan(at));

    // Liczba 16-bitowa ze znakiem.
    private int S16(int at) => BinaryPrimitives.ReadInt16BigEndian(_data.AsSpan(at));

    // Liczba 32-bitowa bez znaku.
    private uint U32(int at) => BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(at));
}
