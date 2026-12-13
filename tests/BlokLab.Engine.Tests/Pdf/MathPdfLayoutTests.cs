using System.Text;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class MathPdfLayoutTests
{
    private static MathNode Node(string expression) => DisplayBuilder.FromRational(ExprParser.Parse(expression).Value!.ToRationalFunction());

    private static (byte[] Pdf, MathBox Box) Draw(MathNode node, double size = 12)
    {
        var document = new PdfDocument("Wzór");
        PdfFont font = document.AddFont(PdfTestKit.Arial(), "Arial");
        MathBox box = new MathPdfLayout(font).Layout(node, size);
        PdfPage page = document.AddPage();
        box.Draw(page, 100, 200);
        return (document.ToBytes(), box);
    }

    private static string Flat(byte[] pdf) => string.Concat(PdfTestKitRuns.TextRuns(pdf).Select(run => run.Text));

    [Fact]
    public void APolynomial_KeepsItsLetters_InOrder()
    {
        (byte[] pdf, _) = Draw(Node("s^2+3*s+2"));

        Assert.Equal("s2 + 3s + 2", Flat(pdf));
    }

    [Fact]
    public void AFraction_IsTallerThanALine_WiderThanItsParts_AndHasABar()
    {
        MathNode line = Node("s+5");
        (byte[] pdf, MathBox fraction) = Draw(Node("(s+5)/(s^2+3*s+2)"));
        (_, MathBox single) = Draw(line);

        Assert.True(fraction.Height > single.Height * 1.8, $"{fraction.Height} vs {single.Height}");
        Assert.True(fraction.Width > single.Width);
        // The bar: one horizontal line stroked at the height of the math axis, above the baseline (y 200 on the page, growing downwards).
        string content = string.Join("\n", PdfTestKit.Streams(pdf).Select(stream => Encoding.ASCII.GetString(stream)).Where(s => s.Contains(" cm\n", StringComparison.Ordinal)));
        Assert.Matches(@"[0-9.]+ 196\.4 m\n[0-9.]+ 196\.4 l\nS", content);
        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        double numeratorY = runs.First(run => run.Text == "s").Y;
        double denominatorY = runs.Last(run => run.Text == "2").Y;
        Assert.True(numeratorY < 196.4 && denominatorY > 196.4);
    }

    [Fact]
    public void APower_PutsTheExponentHigherAndSmaller()
    {
        (byte[] pdf, _) = Draw(Node("s^2"));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        (double X, double Y, string Text) letter = runs.Single(run => run.Text == "s");
        (double X, double Y, string Text) exponent = runs.Single(run => run.Text == "2");
        Assert.True(exponent.Y < letter.Y - 3, $"{exponent.Y} vs {letter.Y}");
        Assert.True(exponent.X > letter.X);
    }

    [Fact]
    public void ASubscript_GoesLowerThanTheLetter()
    {
        (byte[] pdf, _) = Draw(new MathNode.Symbol("G", "1"));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        Assert.True(runs.Single(run => run.Text == "1").Y > runs.Single(run => run.Text == "G").Y + 1);
    }

    [Fact]
    public void AMatrix_HasAllCellsInRowsAndColumns_AndBrackets()
    {
        MathNode matrix = new MathNode.Matrix(new ValueList<ValueList<MathNode>>([
            new ValueList<MathNode>([new MathNode.Symbol("a"), new MathNode.Symbol("b")]),
            new ValueList<MathNode>([new MathNode.Symbol("e"), new MathNode.Symbol("d")]),
        ]));

        (byte[] pdf, MathBox box) = Draw(matrix);

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        Assert.Equal(["a", "b", "e", "d"], runs.Select(run => run.Text));
        Assert.Equal(runs[0].Y, runs[1].Y, 0.01);
        Assert.Equal(runs[0].X, runs[2].X, 0.01);
        Assert.True(runs[2].Y > runs[0].Y + 8);
        Assert.True(runs[1].X > runs[0].X + 8);
        Assert.True(box.Height > 24);
    }

    [Fact]
    public void ASum_WithANegativeTerm_UsesAMinus_AndSumsInsideFactorsGetParentheses()
    {
        (byte[] minus, _) = Draw(Node("s-3"));
        Assert.Equal("s − 3", Flat(minus));

        MathNode product = new MathNode.Product(new ValueList<MathNode>([new MathNode.Symbol("K"), new MathNode.Group(Node("s+1"))]));
        (byte[] grouped, _) = Draw(product);
        Assert.Equal("Ks + 1", Flat(grouped));
    }

    [Fact]
    public void AnEquation_HasEqualsBetweenItsSides_AndTheSizeScalesWithTheFont()
    {
        MathNode equation = MathNode.EquationOf(new MathNode.Symbol("G"), Node("1/(s+1)"));

        (byte[] pdf, MathBox small) = Draw(equation, 10);
        (_, MathBox large) = Draw(equation, 20);

        Assert.StartsWith("G = ", Flat(pdf), StringComparison.Ordinal);
        Assert.Equal(small.Width * 2, large.Width, 0.5);
    }

    [Fact]
    public void ADecimalAndAFractionNumber_AreDrawnAsText_AndAsAStackedFraction()
    {
        (byte[] half, MathBox stacked) = Draw(new MathNode.Number(new BigRational(1, 2)));
        (byte[] decimalText, MathBox line) = Draw(new MathNode.Number(new BigRational(1, 2), NumberStyle.Decimal));

        Assert.Equal("12", Flat(half));
        Assert.Equal("0,5", Flat(decimalText));
        Assert.True(stacked.Height > line.Height);
    }
}

public class MathPdfScriptTests
{
    [Fact]
    public void UnicodeSubscripts_AreDrawnAsSmallLoweredLetters_NotAsMissingGlyphs()
    {
        var document = new PdfDocument("T");
        PdfFont font = document.AddFont(PdfTestKit.Arial(), "Arial");
        MathBox box = new MathPdfLayout(font).Layout(new MathNode.Text("σ₁G₂"), 12);
        box.Draw(document.AddPage(), 100, 200);

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(document.ToBytes());

        Assert.Equal(["σ", "1", "G", "2"], runs.Select(run => run.Text));
        Assert.True(runs[1].Y > runs[0].Y + 1, "The subscript sits lower than the letter.");
        Assert.True(runs[2].X > runs[1].X);
        Assert.True(box.Descent > 12 * 0.22);
    }
}
