using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Solutions;

public class SolutionExportWriterTests
{
    private static Solution Manual()
    {
        MathNode g1 = MathNode.FromSymbol(new Symbol("G1"));
        MathNode g2 = MathNode.FromSymbol(new Symbol("G2"));
        MathNode product = new MathNode.Product(new ValueList<MathNode>([g1, g2]));
        MathNode transfer = new MathNode.Fraction(MathNode.FromSymbol(new Symbol("Y")), MathNode.FromSymbol(new Symbol("U")));
        MathNode equation = new MathNode.Equation(new ValueList<MathNode>([transfer, product]));
        return new(
            "Pętla ze sprzężeniem zwrotnym",
            "Mason",
            [
                new SolutionStep(1, "Redukcja szeregu", "series", new RichTextBuilder().AddText("Łączymy ").AddMath(g1).AddText(" i ").AddMath(g2).AddText(".").Build(), [product]),
                new SolutionStep(2, "Wynik", "result", new RichTextBuilder().AddText("Wyznaczamy transmitancję układu.").Build(), [equation]),
            ],
            equation,
            warnings: ["Układ ma 100% sprzężenia."],
            verifiedBy: ["Mason", "równania"]);
    }

    private static string Approved(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", name)).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();

    private static string Normal(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();

    [Fact]
    public void Markdown_ManualSolution_MatchesApprovedText()
    {
        Assert.Equal(Approved("solution-markdown.md"), Normal(SolutionMarkdownWriter.Write(Manual())));
    }

    [Fact]
    public void Latex_ManualSolution_MatchesApprovedText()
    {
        Assert.Equal(Approved("solution-latex.tex"), Normal(SolutionLatexWriter.Write(Manual())));
    }

    [Fact]
    public void Markdown_BlockFormulaInABody_GoesOnItsOwnLines_AndStrongIsBold()
    {
        MathNode y = MathNode.FromSymbol(new Symbol("Y"));
        Solution solution = new("Zadanie", "Równania",
            [new SolutionStep(1, "Krok", "r", new RichTextBuilder().AddStrong("Uwaga:").AddText(" wzór").AddMath(y, MathDisplayMode.Block).AddText("koniec").Build(), [])],
            y);

        string markdown = Normal(SolutionMarkdownWriter.Write(solution));

        Assert.Contains("**Uwaga:** wzór\n\n$$\nY\n$$\nkoniec", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Latex_EscapesSpecialCharactersInText_ButNotInFormulas()
    {
        MathNode k = MathNode.FromSymbol(new Symbol("K_p"));
        Solution solution = new("Zysk 50% & 5_x", "Mason",
            [new SolutionStep(1, "Krok #1", "r", new RichTextBuilder().AddText("Dla ").AddMath(k).AddText(" > {0}").AddStrong(" ważne").Build(), [])],
            k);

        string latex = Normal(SolutionLatexWriter.Write(solution));

        Assert.Contains(@"\section*{Zysk 50\% \& 5\_x}", latex, StringComparison.Ordinal);
        Assert.Contains(@"\subsection*{1. Krok \#1}", latex, StringComparison.Ordinal);
        Assert.Contains(@"Dla $K_{p}$ > \{0\}\textbf{ ważne}", latex, StringComparison.Ordinal);
    }

    [Fact]
    public void Latex_SeveralFormulasInAStep_AreLinesOfOneAlignBlock()
    {
        MathNode a = MathNode.FromSymbol(new Symbol("A"));
        MathNode b = MathNode.FromSymbol(new Symbol("B"));
        Solution solution = new("T", "M", [new SolutionStep(1, "K", "r", new RichTextBuilder().Build(), [a, b])], b);

        string latex = Normal(SolutionLatexWriter.Write(solution));

        Assert.Contains("\\begin{align*}\n  A \\\\\n  B\n\\end{align*}", latex, StringComparison.Ordinal);
    }

    [Fact]
    public void Escape_CoversEverySpecialCharacter()
    {
        Assert.Equal(@"\textbackslash{}\&\%\$\#\_\{\}\textasciitilde{}\textasciicircum{}", SolutionLatexWriter.Escape(@"\&%$#_{}~^"));
    }
}
