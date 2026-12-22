using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Pdf;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tests.Pdf;

namespace BlokLab.Engine.Tests.Solutions;

/// <summary>The blocks „Dane”, steps, „Wynik”, „Uwagi” and „Sprawdzenie” in text, Markdown, LaTeX and PDF (LTR-025).</summary>
public sealed class SolutionBlocksTests
{
    private static readonly MathNode Expanded = MathNode.EquationOf(new MathNode.Symbol("f"), new MathNode.Symbol("a"));
    private static readonly MathNode Collapsed = MathNode.EquationOf(new MathNode.Symbol("f"), new MathNode.Symbol("b"));

    private static Solution Sample(bool agrees = true) => new(
        "Odwrotna transformata",
        "residua",
        [
            SolutionBlocks.Data(1, "Znaleźć f(t) = ?", new MathNode.Symbol("F")),
            new SolutionStep(2, "Bieguny", "laplace.poles", new RichTextBuilder().AddText("Krok toku.").Build()),
            SolutionBlocks.Result(3, Expanded, Collapsed),
            SolutionBlocks.Notes(4, ["1/1! = 1", "stała przed ℒ⁻¹"]),
            SolutionBlocks.Check(5, "wartość początkowa", SolutionBlocks.InitialValueTheorem, agrees, "f(0⁺) = 0 i lim sF(s) = 0."),
            SolutionBlocks.Check(6, "warunek x(0⁺)", SolutionBlocks.InitialCondition, true, "x(0⁺) = 1."),
        ],
        Expanded);

    [Fact]
    public void TheKinds_AreKept()
    {
        Assert.Equal([StepKind.Data, StepKind.Step, StepKind.Result, StepKind.Notes, StepKind.Check, StepKind.Check], Sample().Steps.Select(step => step.Kind));
        Assert.Equal("zgodne z twierdzeniem o wartości początkowej", Sample().Steps[4].Verdict);
        Assert.Equal("niezgodne z twierdzeniem o wartości początkowej: to błąd programu", Sample(agrees: false).Steps[4].Verdict);
        Assert.Null(Sample().Steps[1].Verdict);
    }

    [Fact]
    public void TheHeadings_NameTheBlocks()
    {
        Assert.Equal(["Dane", "2. Bieguny", "Wynik", "Uwagi", "Sprawdzenie: wartość początkowa", "Sprawdzenie: warunek x(0⁺)"], Sample().Steps.Select(SolutionBlocks.Heading));
        Assert.Equal("Sprawdzenie: wartość początkowa i końcowa", SolutionBlocks.Heading(new SolutionStep(1, "Sprawdzenie: wartość początkowa i końcowa", "x", new RichTextBuilder().Build(), kind: StepKind.Check)));
    }

    [Fact]
    public void TheText_HasEveryBlock()
    {
        string text = SolutionTextWriter.Write(Sample());
        Assert.Contains("Dane\nZnaleźć f(t) = ?".ReplaceLineEndings(), text, StringComparison.Ordinal);
        Assert.Contains("2. Bieguny", text, StringComparison.Ordinal);
        Assert.Contains("Wynik\nPostać rozwinięta i zwinięta.\n  ⟦f = a⟧\n  ⟦f = b⟧".ReplaceLineEndings(), text, StringComparison.Ordinal);
        Assert.Contains("Uwagi\n• 1/1! = 1\n• stała przed ℒ⁻¹".ReplaceLineEndings(), text, StringComparison.Ordinal);
        Assert.Contains("Sprawdzenie: wartość początkowa\nf(0⁺) = 0 i lim sF(s) = 0.\n→ zgodne z twierdzeniem o wartości początkowej".ReplaceLineEndings(), text, StringComparison.Ordinal);
        Assert.Contains("→ zgodne z warunkiem początkowym", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Wynik: ", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheMarkdown_HasEveryBlock()
    {
        string text = SolutionMarkdownWriter.Write(Sample());
        Assert.Contains("## Dane", text, StringComparison.Ordinal);
        Assert.Contains("## 2. Bieguny", text, StringComparison.Ordinal);
        Assert.Contains("## Wynik", text, StringComparison.Ordinal);
        Assert.Contains(@"\boxed{", text, StringComparison.Ordinal);
        Assert.Contains("## Uwagi", text, StringComparison.Ordinal);
        Assert.Contains("## Sprawdzenie: wartość początkowa", text, StringComparison.Ordinal);
        Assert.Contains("*zgodne z twierdzeniem o wartości początkowej*", text, StringComparison.Ordinal);
        Assert.Equal(1, text.Split("## Wynik").Length - 1);
    }

    [Fact]
    public void TheLatex_HasEveryBlock()
    {
        string text = SolutionLatexWriter.Write(Sample());
        Assert.Contains(@"\subsection*{Dane}", text, StringComparison.Ordinal);
        Assert.Contains(@"\subsection*{2. Bieguny}", text, StringComparison.Ordinal);
        Assert.Contains(@"\subsection*{Wynik}", text, StringComparison.Ordinal);
        Assert.Equal(2, text.Split(@"\boxed{").Length - 1);
        Assert.Contains(@"\subsection*{Uwagi}", text, StringComparison.Ordinal);
        Assert.Contains(@"\subsection*{Sprawdzenie: wartość początkowa}", text, StringComparison.Ordinal);
        Assert.Contains(@"\textit{zgodne z warunkiem początkowym}", text, StringComparison.Ordinal);
        Assert.Equal(1, text.Split(@"\subsection*{Wynik}").Length - 1);
    }

    [Fact]
    public void ThePdf_HasEveryBlock()
    {
        IReadOnlyList<PdfBlock> blocks = SolutionPdfBlocks.Of(Sample());
        Assert.Equal(["Odwrotna transformata", "Dane", "2. Bieguny", "Wynik", "Uwagi", "Sprawdzenie: wartość początkowa", "Sprawdzenie: warunek x(0⁺)"],
            blocks.OfType<PdfBlock.Heading>().Select(heading => heading.Text));
        Assert.Equal(2, blocks.OfType<PdfBlock.Formula>().Count(formula => formula.Node is MathNode.Boxed));
        Assert.Contains(blocks, block => block is PdfBlock.Line { Text: "→ zgodne z twierdzeniem o wartości początkowej" });

        var document = new PdfDocument("Rozwiązanie");
        PdfFont regular = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arialbd.ttf"))), "ArialBold");
        new PdfFlowComposer(regular, bold, "Strona {0} z {1}").Compose(document, blocks);
        string text = string.Join(" ", PdfTestKitPages.PageTexts(document.ToBytes()));
        Assert.Contains("Sprawdzenie: wartość początkowa", text, StringComparison.Ordinal);
        Assert.Contains("zgodne z warunkiem początkowym", text, StringComparison.Ordinal);
        Assert.Contains("stała", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ASolutionWithoutAResultBlock_GetsTheResultAtTheEnd()
    {
        var solution = new Solution("T", "M", [new SolutionStep(1, "Krok", "r", new RichTextBuilder().Build())], Expanded);
        Assert.Contains("Wynik: f = a", SolutionTextWriter.Write(solution), StringComparison.Ordinal);
        Assert.Contains(SolutionPdfBlocks.Of(solution), block => block is PdfBlock.Formula { Node: MathNode.Boxed });
    }
}
