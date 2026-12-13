using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Pdf;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Pdf;

public class PdfFlowComposerTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nG1 = 1/(s+2)\nH1 = 3\n";

    private static (byte[] Pdf, int Pages) Compose(IEnumerable<PdfBlock> blocks)
    {
        var document = new PdfDocument("Rozwiązanie");
        PdfFont regular = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arialbd.ttf"))), "ArialBold");
        int pages = new PdfFlowComposer(regular, bold, "Strona {0} z {1}").Compose(document, blocks);
        return (document.ToBytes(), pages);
    }

    private static PdfBlock.Line Long(int words) => new(string.Join(" ", Enumerable.Repeat("słowo", words)));

    [Fact]
    public void AShortDocument_IsOnePage_WithTheFooter()
    {
        (byte[] pdf, int pages) = Compose([new PdfBlock.Heading("Tytuł ćwiczenia", 1), new PdfBlock.Line("Zażółć gęślą jaźń")]);

        Assert.Equal(1, pages);
        string text = PdfTestKitPages.PageTexts(pdf)[0];
        Assert.Contains("Tytuł ćwiczenia", text, StringComparison.Ordinal);
        Assert.Contains("Zażółć gęślą jaźń", text, StringComparison.Ordinal);
        Assert.EndsWith("Strona 1 z 1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ALongLine_WrapsInsideTheColumn()
    {
        (byte[] pdf, _) = Compose([Long(60)]);

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf).Where(run => run.Text.StartsWith("słowo", StringComparison.Ordinal)).ToList();
        Assert.True(runs.Count >= 3, "A line of sixty words needs several rows.");
        TrueTypeFont arial = PdfTestKit.Arial();
        Assert.All(runs, run => Assert.True(arial.Measure(run.Text, 11) <= PdfFlowComposer.ContentWidth + 0.5));
    }

    [Fact]
    public void ManyBlocks_GoToSeveralPages_NumberedAndInOrder()
    {
        PdfBlock[] blocks = [.. Enumerable.Range(0, 80).Select(i => (PdfBlock)new PdfBlock.Line($"Wiersz numer {i}"))];

        (byte[] pdf, int pages) = Compose(blocks);

        Assert.True(pages >= 2, $"{pages}");
        List<string> texts = PdfTestKitPages.PageTexts(pdf);
        Assert.Equal(pages, texts.Count);
        Assert.EndsWith($"Strona 1 z {pages}", texts[0], StringComparison.Ordinal);
        Assert.EndsWith($"Strona {pages} z {pages}", texts[^1], StringComparison.Ordinal);
        Assert.Contains("Wiersz numer 0", texts[0], StringComparison.Ordinal);
        Assert.Contains("Wiersz numer 79", texts[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void AHeading_NeverStaysAloneAtTheBottomOfAPage()
    {
        // Fill the first page almost to the end, then a heading and a paragraph that does not fit after it.
        List<PdfBlock> blocks = [.. Enumerable.Range(0, 40).Select(i => (PdfBlock)new PdfBlock.Line($"Wiersz {i}"))];
        blocks.Add(new PdfBlock.Heading("Nagłówek na końcu", 3));
        blocks.Add(Long(400));

        (byte[] pdf, int pages) = Compose(blocks);

        Assert.True(pages >= 2);
        List<string> texts = PdfTestKitPages.PageTexts(pdf);
        Assert.DoesNotContain("Nagłówek na końcu", texts[0], StringComparison.Ordinal);
        Assert.Contains("Nagłówek na końcu", texts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AFormula_AProseWithMath_AndAPicture_AreAllOnThePage()
    {
        MathNode transfer = DisplayBuilder.FromRational(ExprParser.Parse("1/(s^2+3*s+2)").Value!.ToRationalFunction());
        RichText prose = new RichTextBuilder().AddText("Transmitancja wynosi ").AddMath(transfer, MathDisplayMode.Inline).AddText(" dla układu.").Build();
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));

        (byte[] pdf, int pages) = Compose([
            new PdfBlock.Formula(MathNode.EquationOf(new MathNode.Symbol("G"), transfer)),
            new PdfBlock.Prose(prose),
            new PdfBlock.Picture(diagram, new HashSet<string>()),
        ]);

        Assert.Equal(1, pages);
        string text = PdfTestKitPages.PageTexts(pdf)[0];
        Assert.Contains("Transmitancja", text, StringComparison.Ordinal);
        Assert.Contains("wynosi", text, StringComparison.Ordinal);
        Assert.Contains("dla", text, StringComparison.Ordinal);
        Assert.Contains("G1", text, StringComparison.Ordinal);
        Assert.Contains("Σ", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyList_StillMakesOnePage()
    {
        (_, int pages) = Compose([]);

        Assert.Equal(1, pages);
    }
}
