using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

/// <summary>Helpers to look inside the PDF files the tests make: the Windows font, the streams and the text a reader would extract.</summary>
internal static partial class PdfTestKit
{
    public static TrueTypeFont Arial() => new(File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf")));

    public static string Latin1(byte[] pdf) => Encoding.Latin1.GetString(pdf);

    // Every stream of the file, inflated when it is Flate-compressed, in file order.
    public static List<byte[]> Streams(byte[] pdf)
    {
        string text = Latin1(pdf);
        List<byte[]> streams = [];
        int at = 0;
        while ((at = text.IndexOf(">>\nstream\n", at, StringComparison.Ordinal)) >= 0)
        {
            int start = at + 10;
            int end = text.IndexOf("\nendstream", start, StringComparison.Ordinal);
            int dictStart = text.LastIndexOf("<<", at, StringComparison.Ordinal);
            string dictionary = text[dictStart..at];
            byte[] body = pdf[start..end];
            if (dictionary.Contains("FlateDecode", StringComparison.Ordinal))
            {
                using var input = new MemoryStream(body);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var result = new MemoryStream();
                zlib.CopyTo(result);
                body = result.ToArray();
            }

            streams.Add(body);
            at = end;
        }

        return streams;
    }

    // The text a PDF reader would copy: the glyph strings of the pages mapped back through the ToUnicode table.
    public static string ExtractText(byte[] pdf)
    {
        List<byte[]> streams = Streams(pdf);
        Dictionary<int, string> map = [];
        foreach (byte[] stream in streams)
        {
            string s = Encoding.ASCII.GetString(stream);
            if (!s.Contains("beginbfchar", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (Match m in BfChar().Matches(s))
            {
                map[Convert.ToInt32(m.Groups[1].Value, 16)] = Encoding.BigEndianUnicode.GetString(Convert.FromHexString(m.Groups[2].Value));
            }
        }

        var text = new StringBuilder();
        foreach (byte[] stream in streams)
        {
            string s = Encoding.ASCII.GetString(stream);
            foreach (Match m in TextShow().Matches(s))
            {
                string hex = m.Groups[1].Value;
                for (int i = 0; i + 4 <= hex.Length; i += 4)
                {
                    int glyph = Convert.ToInt32(hex.Substring(i, 4), 16);
                    text.Append(map.TryGetValue(glyph, out string? letter) ? letter : "?");
                }

                text.Append('\n');
            }
        }

        return text.ToString();
    }

    [GeneratedRegex("<([0-9A-F]{4})> <([0-9A-F]+)>")]
    private static partial Regex BfChar();

    [GeneratedRegex("<([0-9A-F]+)> Tj")]
    private static partial Regex TextShow();
}

internal static partial class PdfTestKitRuns
{
    // Every piece of text with the place of its left end on the page and the text itself, in drawing order.
    public static List<(double X, double Y, string Text)> TextRuns(byte[] pdf)
    {
        List<byte[]> streams = PdfTestKit.Streams(pdf);
        Dictionary<int, string> map = [];
        foreach (byte[] stream in streams)
        {
            string s = System.Text.Encoding.ASCII.GetString(stream);
            foreach (System.Text.RegularExpressions.Match m in BfChar().Matches(s))
            {
                map[Convert.ToInt32(m.Groups[1].Value, 16)] = System.Text.Encoding.BigEndianUnicode.GetString(Convert.FromHexString(m.Groups[2].Value));
            }
        }

        List<(double, double, string)> runs = [];
        foreach (byte[] stream in streams)
        {
            string s = System.Text.Encoding.ASCII.GetString(stream);
            foreach (System.Text.RegularExpressions.Match m in Show().Matches(s))
            {
                string hex = m.Groups[3].Value;
                var text = new System.Text.StringBuilder();
                for (int i = 0; i + 4 <= hex.Length; i += 4)
                {
                    text.Append(map.GetValueOrDefault(Convert.ToInt32(hex.Substring(i, 4), 16), "?"));
                }

                runs.Add((double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), text.ToString()));
            }
        }

        return runs;
    }

    [System.Text.RegularExpressions.GeneratedRegex("<([0-9A-F]{4})> <([0-9A-F]+)>")]
    private static partial System.Text.RegularExpressions.Regex BfChar();

    [System.Text.RegularExpressions.GeneratedRegex(@"1 0 0 -1 (-?[0-9.]+) (-?[0-9.]+) Tm <([0-9A-F]+)> Tj")]
    private static partial System.Text.RegularExpressions.Regex Show();
}

internal static class PdfTestKitPages
{
    // The text of every page, in page order (all pieces of the page joined with "|").
    public static List<string> PageTexts(byte[] pdf)
    {
        List<(double X, double Y, string Text)> all = PdfTestKitRuns.TextRuns(pdf);
        List<byte[]> streams = PdfTestKit.Streams(pdf);
        List<string> pages = [];
        int taken = 0;
        foreach (byte[] stream in streams)
        {
            string s = System.Text.Encoding.ASCII.GetString(stream);
            if (!s.Contains(" cm\n", StringComparison.Ordinal))
            {
                continue;
            }

            int count = System.Text.RegularExpressions.Regex.Matches(s, "Tm <[0-9A-F]+> Tj").Count;
            pages.Add(string.Join("|", all.Skip(taken).Take(count).Select(run => run.Text)));
            taken += count;
        }

        return pages;
    }
}
