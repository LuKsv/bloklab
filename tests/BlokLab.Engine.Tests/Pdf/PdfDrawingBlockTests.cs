using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class PdfDrawingBlockTests
{
    private static (byte[] Pdf, int Pages) Compose(IEnumerable<PdfBlock> blocks)
    {
        var document = new PdfDocument("Rysunek");
        PdfFont regular = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arialbd.ttf"))), "ArialBold");
        int pages = new PdfFlowComposer(regular, bold, "Strona {0} z {1}").Compose(document, blocks);
        return (document.ToBytes(), pages);
    }

    [Fact]
    public void ADrawing_IsPaintedInsideTheColumn_AtAScale()
    {
        List<(double Left, double Top, double Scale)> calls = [];
        PdfBlock.Drawing drawing = new(1000, 200, (page, font, left, top, scale) =>
        {
            calls.Add((left, top, scale));
            page.Line(left, top, left + (1000 * scale), top);
            page.Text(font, 12 * scale, left, top + 20, "u_C(t)");
        });

        (byte[] pdf, int pages) = Compose([new PdfBlock.Heading("Obwód", 1), drawing]);

        Assert.Equal(1, pages);
        (double left, double top, double scale) = Assert.Single(calls);
        Assert.Equal(PdfFlowComposer.ContentWidth / 1000, scale, 9);
        Assert.True(left >= 0 && top > 0);
        Assert.Contains("u_C(t)", PdfTestKitPages.PageTexts(pdf)[0], StringComparison.Ordinal);
    }

    [Fact]
    public void ASmallDrawing_IsNotEnlarged_AndIsCentred()
    {
        double? seen = null;
        double? at = null;
        PdfBlock.Drawing drawing = new(100, 50, (_, _, left, _, scale) => (seen, at) = (scale, left));

        Compose([drawing]);

        Assert.Equal(0.8, seen!.Value, 9);
        Assert.True(at > 100);
    }

    [Fact]
    public void ManyDrawings_GoOnNextPages()
    {
        int painted = 0;
        PdfBlock.Drawing drawing = new(400, 300, (_, _, _, _, _) => painted++);

        (_, int pages) = Compose(Enumerable.Repeat<PdfBlock>(drawing, 8));

        Assert.Equal(8, painted);
        Assert.True(pages >= 3);
    }
}
