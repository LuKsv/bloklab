using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Solutions;

public class SolutionTextWriterTests
{
    [Fact]
    public void Write_ManualSolution_MatchesApprovedText()
    {
        MathNode g1 = MathNode.FromSymbol(new Symbol("G1"));
        MathNode g2 = MathNode.FromSymbol(new Symbol("G2"));
        MathNode product = new MathNode.Product(new ValueList<MathNode>([g1, g2]));
        MathNode transfer = new MathNode.Fraction(MathNode.FromSymbol(new Symbol("Y")), MathNode.FromSymbol(new Symbol("U")));
        MathNode equation = new MathNode.Equation(new ValueList<MathNode>([transfer, product]));
        Solution solution = new(
            "Pętla ze sprzężeniem zwrotnym",
            "Mason",
            [
                new SolutionStep(1, "Redukcja szeregu", "series", new RichTextBuilder().AddText("Łączymy G₁ i G₂.").Build(), [product]),
                new SolutionStep(2, "Wynik", "result", new RichTextBuilder().AddText("Wyznaczamy transmitancję układu.").Build(), [equation]),
            ],
            equation,
            verifiedBy: ["Mason", "równania"]);

        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "solution-text.txt"))
            .Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();
        string actual = SolutionTextWriter.Write(solution).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Write_WithWarningAndEmptySteps_IncludesNotesAndFinalResult()
    {
        Solution solution = new("Zadanie", "Równania", [], MathNode.FromSymbol(new Symbol("Y")), warnings: ["Brak danych."]);

        string text = SolutionTextWriter.Write(solution);

        Assert.Contains("Wynik: Y", text);
        Assert.Contains("Uwagi:\n• Brak danych.", text.Replace("\r\n", "\n", StringComparison.Ordinal));
    }
}
