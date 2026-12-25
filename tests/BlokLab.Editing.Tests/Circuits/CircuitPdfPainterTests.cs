using System.Collections.Immutable;
using System.IO.Compression;
using System.Text;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Pdf;

namespace BlokLab.Editing.Tests.Circuits;

public sealed class CircuitPdfPainterTests
{
    private static Circuit Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => error.Message)));
        return task.Circuit;
    }

    private static string Pdf(PdfBlock block)
    {
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        PdfDocument document = new("Obwód");
        PdfFont regular = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(fonts, "arial.ttf"))), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(fonts, "arialbd.ttf"))), "ArialBold");
        new PdfFlowComposer(regular, bold, "Strona {0} z {1}").Compose(document, [block]);
        return Inflated(document.ToBytes());
    }

    private static string Inflated(byte[] pdf)
    {
        string raw = Encoding.Latin1.GetString(pdf);
        StringBuilder text = new();
        int at = 0;
        while ((at = raw.IndexOf(">>\nstream\n", at, StringComparison.Ordinal)) >= 0)
        {
            int start = at + ">>\nstream\n".Length;
            int end = raw.IndexOf("endstream", start, StringComparison.Ordinal);
            try
            {
                using ZLibStream zlib = new(new MemoryStream(pdf, start, end - start), CompressionMode.Decompress);
                using StreamReader reader = new(zlib, Encoding.Latin1);
                text.Append(reader.ReadToEnd());
            }
            catch (InvalidDataException)
            {
                text.Append(raw, start, end - start);
            }

            at = end;
        }

        return text.ToString();
    }

    [Fact]
    public void AStepPicture_IsADrawingOfTheLayout()
    {
        Circuit circuit = Parse(CircuitLayoutTests.Task5);
        CircuitLayout layout = CircuitLayout.Of(circuit, operatorForm: true);

        PdfBlock.Drawing drawing = Assert.IsType<PdfBlock.Drawing>(CircuitPdfPainter.PictureOf(new CircuitSnapshot(circuit, Operator: true, "C,L")));

        Assert.Equal(layout.Width, drawing.Width);
        Assert.Equal(layout.DrawingHeight, drawing.Height);
        Assert.Null(CircuitPdfPainter.PictureOf("not a circuit"));
        Assert.Null(CircuitPdfPainter.PictureOf(new CircuitSnapshot(Circuit.Empty, Operator: false)));
    }

    [Fact]
    public void ThePainting_DrawsWiresSymbolsAndTheAccent()
    {
        PdfBlock.Drawing drawing = CircuitPdfPainter.Of(CircuitLayout.Of(Parse(CircuitLayoutTests.Task5)), new HashSet<string>(["R"], StringComparer.Ordinal));

        string pdf = Pdf(drawing);

        Assert.Contains(" re\nS", pdf, StringComparison.Ordinal);
        Assert.Contains(" c\n", pdf, StringComparison.Ordinal);
        Assert.Contains("0.145 0.388 0.922 RG", pdf, StringComparison.Ordinal);
    }
}
