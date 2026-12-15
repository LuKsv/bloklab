using System.Text;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

/// <summary>The formula nodes of the Laplace section drawn into a PDF (LAL-008).</summary>
public class MathPdfLayoutFunctionNodesTests
{
    private static MathNode N(long value) => new MathNode.Number(new BigRational(value));

    private static MathNode Sym(string letter, string? subscript = null) => new MathNode.Symbol(letter, subscript);

    private static MathNode Sum(MathNode left, MathNode right) => MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right));

    private static (byte[] Pdf, MathBox Box) Draw(MathNode node, double size = 12)
    {
        var document = new PdfDocument("Wzór");
        PdfFont font = document.AddFont(PdfTestKit.Arial(), "Arial");
        MathBox box = new MathPdfLayout(font).Layout(node, size);
        PdfPage page = document.AddPage();
        box.Draw(page, 100, 200);
        return (document.ToBytes(), box);
    }

    private static string Content(byte[] pdf) =>
        string.Join("\n", PdfTestKit.Streams(pdf).Select(stream => Encoding.ASCII.GetString(stream)).Where(s => s.Contains(" cm\n", StringComparison.Ordinal)));

    public static TheoryData<string, MathNode> Nodes() => new()
    {
        { "root", new MathNode.Root(Sum(Sym("x"), N(1))) },
        { "cube root", new MathNode.Root(Sym("x"), N(3)) },
        { "function", new MathNode.Function("sin", MathNode.ProductOf(N(3), Sym("t"))) },
        { "curly function", new MathNode.Function("ℒ", Sym("f"), FunctionBrackets.Curly) },
        { "inverse transform", new MathNode.Function("ℒ⁻¹", Sym("F"), FunctionBrackets.Curly) },
        { "bare function", new MathNode.Function("cos", Sym("t"), FunctionBrackets.None) },
        { "prime", new MathNode.Derivative(Sym("x"), 2) },
        { "fourth derivative", new MathNode.Derivative(Sym("x"), 4) },
        { "Leibniz", new MathNode.Derivative(Sym("x"), 2, DerivativeNotation.Leibniz) },
        { "initial value", new MathNode.Evaluated(Sym("x"), new MathNode.OneSided(N(0))) },
        { "value with a bar", new MathNode.Evaluated(Sym("F"), MathNode.Negate(N(2)), Sym("s")) },
        { "step", new MathNode.Step(Sum(Sym("t"), N(1))) },
        { "delta", new MathNode.Delta(Sym("t")) },
        { "highlight", new MathNode.Highlight(Sym("x"), HighlightKind.New) },
        { "cancel", new MathNode.Cancel(Sym("s")) },
        { "limit", new MathNode.Limit(Sym("F"), Sym("s"), Sym("s", "k")) },
        { "boxed", new MathNode.Boxed(Sym("x")) },
        { "chain", DisplayBuilder.ChainOf(Sym("y"), N(1), N(2), N(3)) },
    };

    [Theory]
    [MemberData(nameof(Nodes))]
    public void EveryNode_IsLaidOutAndDrawn(string name, MathNode node)
    {
        (byte[] pdf, MathBox box) = Draw(node);

        Assert.True(box.Width > 0 && box.Height > 0, name);
        Assert.NotEmpty(pdf);
    }

    [Fact]
    public void Root_IsWiderAndTallerThanItsRadicand_AndDrawsTheSign()
    {
        (_, MathBox inner) = Draw(Sym("x"));
        (byte[] pdf, MathBox root) = Draw(new MathNode.Root(Sym("x")));

        Assert.True(root.Width > inner.Width + 4);
        Assert.True(root.Ascent > inner.Ascent);
        Assert.Contains(" l\n", Content(pdf), StringComparison.Ordinal);
        Assert.Equal("x", string.Concat(PdfTestKitRuns.TextRuns(pdf).Select(run => run.Text)));
    }

    [Fact]
    public void LeibnizDerivative_StacksTheDifferentials()
    {
        (byte[] pdf, _) = Draw(new MathNode.Derivative(Sym("x"), 1, DerivativeNotation.Leibniz));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        double upper = runs.First(run => run.Text == "x").Y;
        double lower = runs.First(run => run.Text == "t").Y;
        Assert.True(lower > upper + 5, $"{upper} vs {lower}");
    }

    [Fact]
    public void Chain_PutsTheEqualsSignsInOneColumn()
    {
        (byte[] pdf, MathBox box) = Draw(DisplayBuilder.ChainOf(Sym("y", "wy"), N(1), N(22)));

        List<(double X, double Y, string Text)> equals = [.. PdfTestKitRuns.TextRuns(pdf).Where(run => run.Text.Contains('=', StringComparison.Ordinal))];
        Assert.Equal(2, equals.Count);
        Assert.Equal(equals[0].X, equals[1].X, 3);
        Assert.True(equals[1].Y > equals[0].Y + 8);
        Assert.True(box.Descent > 8);
    }

    [Fact]
    public void LimitVariable_StandsBelowTheWord()
    {
        (byte[] pdf, _) = Draw(new MathNode.Limit(Sym("F"), Sym("s"), N(0)));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        double word = runs.First(run => run.Text == "lim").Y;
        double variable = runs.First(run => run.Text == "s").Y;
        Assert.True(variable > word + 3);
    }

    [Fact]
    public void ValueWithABar_LowersTheVariableAndThePoint()
    {
        (byte[] pdf, MathBox box) = Draw(new MathNode.Evaluated(Sym("F"), N(2), Sym("s")));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        Assert.True(runs.First(run => run.Text == "s").Y > runs.First(run => run.Text == "F").Y + 3);
        Assert.True(box.Descent > 4);
    }

    [Fact]
    public void Highlight_FillsARectangleBehindTheText_AndKeepsTheText()
    {
        (_, MathBox plain) = Draw(Sym("x"));
        (byte[] pdf, MathBox marked) = Draw(new MathNode.Highlight(Sym("x"), HighlightKind.Replaced));

        Assert.True(marked.Width > plain.Width);
        Assert.Contains(" re\n", Content(pdf), StringComparison.Ordinal);
        Assert.Equal("x", string.Concat(PdfTestKitRuns.TextRuns(pdf).Select(run => run.Text)));
    }

    [Fact]
    public void Cancel_AddsAStroke_WithoutChangingTheSize()
    {
        (byte[] plainPdf, MathBox plain) = Draw(Sym("s"));
        (byte[] pdf, MathBox crossed) = Draw(new MathNode.Cancel(Sym("s")));

        Assert.Equal(plain.Width, crossed.Width, 6);
        Assert.True(Content(pdf).Split('\n').Count(line => line == "S") > Content(plainPdf).Split('\n').Count(line => line == "S"));
    }

    [Fact]
    public void Boxed_IsBiggerThanItsContent()
    {
        (_, MathBox plain) = Draw(Sym("x"));
        (byte[] pdf, MathBox boxed) = Draw(new MathNode.Boxed(Sym("x")));

        Assert.True(boxed.Width > plain.Width + 4);
        Assert.True(boxed.Height > plain.Height + 4);
        Assert.Contains(" re\n", Content(pdf), StringComparison.Ordinal);
    }

    [Fact]
    public void OneSidedZero_RaisesThePlus()
    {
        (byte[] pdf, _) = Draw(new MathNode.OneSided(N(0)));

        List<(double X, double Y, string Text)> runs = PdfTestKitRuns.TextRuns(pdf);
        Assert.True(runs.First(run => run.Text == "+").Y < runs.First(run => run.Text == "0").Y - 3);
    }
}
