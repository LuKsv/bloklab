using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class PdfCoverTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nG1 = 1/(s+2)\nH1 = 3\n";

    private static byte[] Make(bool withCover, string? header, int lines, out int pages)
    {
        var document = new PdfDocument("Rozwiązanie");
        PdfFont regular = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arialbd.ttf"))), "ArialBold");
        MathNode result = DisplayBuilder.FromRational(ExprParser.Parse("1/(s^2+3*s+2)").Value!.ToRationalFunction());
        PdfCover? cover = withCover
            ? new PdfCover("Rozwiązanie zadania", "Pętla ze sprzężeniem zwrotnym", AutoLayout.Arrange(BlokScriptParser.Parse(Loop)), "Wynik", [MathNode.EquationOf(new MathNode.Symbol("G"), result)], "Data: 13 grudnia 2026 · BlokLab 1.0")
            : null;
        PdfBlock[] blocks = [.. Enumerable.Range(0, lines).Select(i => (PdfBlock)new PdfBlock.Line($"Wiersz {i}"))];
        pages = new PdfFlowComposer(regular, bold, "Strona {0} z {1}").Compose(document, blocks, cover, header);
        return document.ToBytes();
    }

    [Fact]
    public void TheCover_IsTheFirstPage_WithTitleTaskDiagramResultAndFooter()
    {
        byte[] pdf = Make(true, "zadanie.pdf", 3, out int pages);

        Assert.Equal(2, pages);
        string cover = PdfTestKitPages.PageTexts(pdf)[0];
        foreach (string expected in new[] { "Rozwiązanie zadania", "Pętla ze sprzężeniem zwrotnym", "G1", "Σ", "Wynik", "Data: 13 grudnia 2026 · BlokLab 1.0" })
        {
            Assert.Contains(expected, cover, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Strona", cover, StringComparison.Ordinal);
        Assert.DoesNotContain("zadanie.pdf", cover, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNumbering_CountsTheCover_AndTheHeaderIsOnTheOtherPages()
    {
        byte[] pdf = Make(true, "zadanie.pdf", 120, out int pages);

        List<string> texts = PdfTestKitPages.PageTexts(pdf);
        Assert.Equal(pages, texts.Count);
        Assert.True(pages >= 4);
        Assert.Contains($"Strona 2 z {pages}", texts[1], StringComparison.Ordinal);
        Assert.Contains($"Strona {pages} z {pages}", texts[^1], StringComparison.Ordinal);
        Assert.All(texts.Skip(1), text => Assert.Contains("zadanie.pdf", text, StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutACoverAndHeader_NothingChanges()
    {
        byte[] pdf = Make(false, null, 3, out int pages);

        Assert.Equal(1, pages);
        string text = PdfTestKitPages.PageTexts(pdf)[0];
        Assert.EndsWith("Strona 1 z 1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("zadanie.pdf", text, StringComparison.Ordinal);
    }
}
