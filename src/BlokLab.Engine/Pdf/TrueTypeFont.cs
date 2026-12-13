using System.Buffers.Binary;
using System.Text;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// A TrueType font read from its file bytes: the widths of letters, the letter → glyph table and a copy with only the glyphs that
/// are used (to embed in a PDF). Only the plain `glyf` outlines are supported (no CFF/OpenType-PostScript fonts).
/// </summary>
public sealed class TrueTypeFont
{
    private readonly byte[] _data;
    private readonly Dictionary<string, (int Offset, int Length)> _tables = [];
    private readonly int _numHMetrics;
    private readonly int _cmapOffset;
    private readonly int _cmapFormat;
    private readonly int _locaFormat;

    /// <summary>Reads a font; fails with <see cref="ArgumentException"/> (in Polish) when it is not a usable TrueType file.</summary>
    public TrueTypeFont(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
        if (data.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(data) is not (0x00010000 or 0x74727565))
        {
            throw new ArgumentException("To nie jest czcionka TrueType (.ttf).", nameof(data));
        }

        int count = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4));
        for (int i = 0; i < count; i++)
        {
            int entry = 12 + (i * 16);
            string tag = Encoding.ASCII.GetString(data, entry, 4);
            _tables[tag] = (checked((int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(entry + 8))), checked((int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(entry + 12))));
        }

        foreach (string required in new[] { "head", "hhea", "maxp", "hmtx", "loca", "glyf" })
        {
            if (!_tables.ContainsKey(required))
            {
                throw new ArgumentException($"W czcionce brakuje tablicy „{required}”.", nameof(data));
            }
        }

        int head = _tables["head"].Offset;
        UnitsPerEm = U16(head + 18);
        _locaFormat = S16(head + 50);
        BoundingBox = (S16(head + 36), S16(head + 38), S16(head + 40), S16(head + 42));
        int hhea = _tables["hhea"].Offset;
        Ascent = S16(hhea + 4);
        Descent = S16(hhea + 6);
        _numHMetrics = U16(hhea + 34);
        GlyphCount = U16(_tables["maxp"].Offset + 4);
        (_cmapOffset, _cmapFormat) = _tables.ContainsKey("cmap") ? FindCmap() : (-1, 0);
    }

    /// <summary>Font units in one em.</summary>
    public int UnitsPerEm { get; }

    /// <summary>The height above the baseline, in font units.</summary>
    public int Ascent { get; }

    /// <summary>The depth under the baseline in font units (negative).</summary>
    public int Descent { get; }

    /// <summary>The number of glyphs.</summary>
    public int GlyphCount { get; }

    /// <summary>The box around all glyphs (left, bottom, right, top), in font units.</summary>
    public (int Left, int Bottom, int Right, int Top) BoundingBox { get; }

    /// <summary>The glyph of a letter; 0 (the "missing" glyph) when the font has none.</summary>
    public int GlyphIndex(int codePoint)
    {
        int cmap = _cmapOffset;
        if (cmap < 0)
        {
            return 0;
        }

        if (_cmapFormat == 12)
        {
            int groups = (int)U32(cmap + 12);
            for (int i = 0; i < groups; i++)
            {
                int g = cmap + 16 + (i * 12);
                uint start = U32(g);
                uint end = U32(g + 4);
                if (codePoint >= start && codePoint <= end)
                {
                    return (int)(U32(g + 8) + (uint)(codePoint - start));
                }
            }

            return 0;
        }

        if (codePoint > 0xFFFF)
        {
            return 0;
        }

        int segCount = U16(cmap + 6) / 2;
        int endCodes = cmap + 14;
        int startCodes = endCodes + (segCount * 2) + 2;
        int deltas = startCodes + (segCount * 2);
        int rangeOffsets = deltas + (segCount * 2);
        for (int i = 0; i < segCount; i++)
        {
            if (codePoint > U16(endCodes + (i * 2)))
            {
                continue;
            }

            int start = U16(startCodes + (i * 2));
            if (codePoint < start)
            {
                return 0;
            }

            int delta = S16(deltas + (i * 2));
            int range = U16(rangeOffsets + (i * 2));
            if (range == 0)
            {
                return (codePoint + delta) & 0xFFFF;
            }

            int glyph = U16(rangeOffsets + (i * 2) + range + ((codePoint - start) * 2));
            return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
        }

        return 0;
    }

    /// <summary>The advance width of a glyph in font units.</summary>
    public int AdvanceWidth(int glyph)
    {
        int index = Math.Clamp(glyph, 0, Math.Max(0, _numHMetrics - 1));
        return U16(_tables["hmtx"].Offset + (index * 4));
    }

    /// <summary>The width of a text at a size in points (the advances of its letters; no kerning).</summary>
    public double Measure(string text, double size)
    {
        ArgumentNullException.ThrowIfNull(text);
        double units = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            units += AdvanceWidth(GlyphIndex(rune.Value));
        }

        return units * size / UnitsPerEm;
    }

    /// <summary>
    /// A font file that keeps the numbering of glyphs but holds the outlines of only <paramref name="glyphs"/> (and the glyphs they are built from);
    /// the other glyphs are empty. This is what is embedded in a PDF.
    /// </summary>
    public byte[] Subset(IEnumerable<int> glyphs)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        HashSet<int> keep = [0];
        Queue<int> queue = new(glyphs.Where(glyph => glyph >= 0 && glyph < GlyphCount));
        while (queue.Count > 0)
        {
            int glyph = queue.Dequeue();
            if (!keep.Add(glyph) && glyph != 0)
            {
                continue;
            }

            foreach (int part in ComponentsOf(glyph))
            {
                if (!keep.Contains(part))
                {
                    queue.Enqueue(part);
                }
            }
        }

        using var glyf = new MemoryStream();
        byte[] loca = new byte[(GlyphCount + 1) * 4];
        for (int glyph = 0; glyph < GlyphCount; glyph++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(glyph * 4), (uint)glyf.Length);
            if (keep.Contains(glyph))
            {
                (int offset, int length) = GlyphRange(glyph);
                glyf.Write(_data, _tables["glyf"].Offset + offset, length);
                while (glyf.Length % 4 != 0)
                {
                    glyf.WriteByte(0);
                }
            }
        }

        BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(GlyphCount * 4), (uint)glyf.Length);

        byte[] head = Table("head");
        BinaryPrimitives.WriteUInt32BigEndian(head.AsSpan(8), 0);      // checksum adjustment
        BinaryPrimitives.WriteInt16BigEndian(head.AsSpan(50), 1);      // long loca
        SortedDictionary<string, byte[]> tables = new(StringComparer.Ordinal)
        {
            ["glyf"] = glyf.ToArray(),
            ["head"] = head,
            ["hhea"] = Table("hhea"),
            ["hmtx"] = Table("hmtx"),
            ["loca"] = loca,
            ["maxp"] = Table("maxp"),
        };
        return BuildFile(tables);
    }

    private byte[] Table(string tag) => _data.AsSpan(_tables[tag].Offset, _tables[tag].Length).ToArray();

    // Offset (inside glyf) and length of the outline of a glyph; empty glyphs have length 0.
    private (int Offset, int Length) GlyphRange(int glyph)
    {
        int loca = _tables["loca"].Offset;
        int start;
        int end;
        if (_locaFormat == 0)
        {
            start = U16(loca + (glyph * 2)) * 2;
            end = U16(loca + ((glyph + 1) * 2)) * 2;
        }
        else
        {
            start = (int)U32(loca + (glyph * 4));
            end = (int)U32(loca + ((glyph + 1) * 4));
        }

        return (start, Math.Max(0, end - start));
    }

    // The glyphs a composite glyph is made of (none for a simple glyph).
    private IEnumerable<int> ComponentsOf(int glyph)
    {
        (int offset, int length) = GlyphRange(glyph);
        if (length < 10)
        {
            yield break;
        }

        int at = _tables["glyf"].Offset + offset;
        if (S16(at) >= 0)
        {
            yield break;
        }

        at += 10;
        while (true)
        {
            int flags = U16(at);
            yield return U16(at + 2);
            at += 4 + ((flags & 0x1) != 0 ? 4 : 2);
            at += (flags & 0x8) != 0 ? 2 : (flags & 0x40) != 0 ? 4 : (flags & 0x80) != 0 ? 8 : 0;
            if ((flags & 0x20) == 0)
            {
                yield break;
            }
        }
    }

    private (int Offset, int Format) FindCmap()
    {
        int cmap = _tables["cmap"].Offset;
        int count = U16(cmap + 2);
        (int Offset, int Format, int Rank) best = (0, 0, -1);
        for (int i = 0; i < count; i++)
        {
            int platform = U16(cmap + 4 + (i * 8));
            int encoding = U16(cmap + 6 + (i * 8));
            int offset = cmap + (int)U32(cmap + 8 + (i * 8));
            int format = U16(offset);
            int rank = (platform, encoding, format) switch
            {
                (3, 10, 12) => 4,
                (3, 1, 4) => 3,
                (0, _, 12) => 2,
                (0, _, 4) => 1,
                _ => -1,
            };
            if (rank > best.Rank)
            {
                best = (offset, format, rank);
            }
        }

        return best.Rank < 0 ? throw new ArgumentException("Czcionka nie ma tablicy znaków w obsługiwanym formacie.") : (best.Offset, best.Format);
    }

    private static byte[] BuildFile(SortedDictionary<string, byte[]> tables)
    {
        int count = tables.Count;
        int entrySelector = (int)Math.Floor(Math.Log2(count));
        int searchRange = (1 << entrySelector) * 16;
        int headerSize = 12 + (count * 16);
        using var output = new MemoryStream();
        Span<byte> header = stackalloc byte[12];
        BinaryPrimitives.WriteUInt32BigEndian(header, 0x00010000);
        BinaryPrimitives.WriteUInt16BigEndian(header[4..], (ushort)count);
        BinaryPrimitives.WriteUInt16BigEndian(header[6..], (ushort)searchRange);
        BinaryPrimitives.WriteUInt16BigEndian(header[8..], (ushort)entrySelector);
        BinaryPrimitives.WriteUInt16BigEndian(header[10..], (ushort)((count * 16) - searchRange));
        output.Write(header);
        int offset = headerSize;
        byte[] directory = new byte[count * 16];
        int index = 0;
        foreach ((string tag, byte[] bytes) in tables)
        {
            Encoding.ASCII.GetBytes(tag, directory.AsSpan(index * 16));
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 4), Checksum(bytes));
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 8), (uint)offset);
            BinaryPrimitives.WriteUInt32BigEndian(directory.AsSpan((index * 16) + 12), (uint)bytes.Length);
            offset += (bytes.Length + 3) & ~3;
            index++;
        }

        output.Write(directory);
        foreach (byte[] bytes in tables.Values)
        {
            output.Write(bytes);
            for (int pad = bytes.Length; (pad & 3) != 0; pad++)
            {
                output.WriteByte(0);
            }
        }

        return output.ToArray();
    }

    private static uint Checksum(byte[] bytes)
    {
        uint sum = 0;
        for (int i = 0; i < bytes.Length; i += 4)
        {
            uint word = 0;
            for (int j = 0; j < 4; j++)
            {
                word = (word << 8) | (i + j < bytes.Length ? bytes[i + j] : (byte)0);
            }

            sum += word;
        }

        return sum;
    }

    private int U16(int at) => BinaryPrimitives.ReadUInt16BigEndian(_data.AsSpan(at));

    private int S16(int at) => BinaryPrimitives.ReadInt16BigEndian(_data.AsSpan(at));

    private uint U32(int at) => BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(at));
}
