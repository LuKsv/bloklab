using System.Text;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Pdf;

namespace BlokLab.Engine.Tests.Pdf;

public class DiagramPdfPainterTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nG1 = 1/(s+2)\nH1 = 3\n";

    private static (byte[] Pdf, double Height, string Content) Paint(string script, double width = 480, double height = 300)
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(script));
        var document = new PdfDocument("Schemat");
        PdfFont font = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfPage page = document.AddPage();
        double used = new DiagramPdfPainter(font).Draw(page, diagram, 40, 60, width, height);
        byte[] pdf = document.ToBytes();
        string content = string.Join("\n", PdfTestKit.Streams(pdf).Select(stream => Encoding.ASCII.GetString(stream)).Where(s => s.Contains(" cm\n", StringComparison.Ordinal)));
        return (pdf, used, content);
    }

    [Fact]
    public void TheNamesAndFormulas_AreRealTextInThePdf()
    {
        (byte[] pdf, _, _) = Paint(Loop);

        string text = string.Concat(PdfTestKitRuns.TextRuns(pdf).Select(run => run.Text + "|"));
        foreach (string expected in new[] { "U|", "Y|", "G1|", "H1|", "Σ|", "+|", "−|" })
        {
            Assert.Contains(expected, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EveryWireIsALine_WithAnArrowhead_AndEveryBlockARectangle()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));
        (_, _, string content) = Paint(Loop);

        int blocks = diagram.Elements.OfType<BlockElement>().Count();
        int rectangles = content.Split('\n').Count(line => line.EndsWith(" re", StringComparison.Ordinal));
        int heads = content.Split('\n').Count(line => line == "f");
        Assert.Equal(blocks, rectangles);
        Assert.True(heads >= diagram.Wires.Length, $"{heads} fills for {diagram.Wires.Length} wires");
        Assert.True(content.Split('\n').Count(line => line == "S") >= diagram.Wires.Length);
    }

    [Fact]
    public void TheDrawing_StaysInsideTheBox_AndTheHeightIsReported()
    {
        (_, double used, string content) = Paint(Loop, 300, 120);

        Assert.InRange(used, 1, 120.001);
        // Every coordinate pair of a path point lies inside [40, 340] x [60, 180] (a little slack for the arrowheads).
        foreach (string line in content.Split('\n').Where(line => line.EndsWith(" l", StringComparison.Ordinal) || line.EndsWith(" m", StringComparison.Ordinal)))
        {
            string[] parts = line.Split(' ');
            double x = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            double y = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            Assert.InRange(x, 38, 342);
            Assert.InRange(y, 58, 182);
        }
    }

    [Fact]
    public void AnEmptyDiagram_DrawsNothing()
    {
        var document = new PdfDocument("T");
        PdfFont font = document.AddFont(PdfTestKit.Arial(), "Arial");
        PdfPage page = document.AddPage();

        Assert.Equal(0, new DiagramPdfPainter(font).Draw(page, Diagram.Empty, 0, 0, 100, 100));
    }

    [Fact]
    public void ABiggerBox_GivesALargerPicture_UpToTheLimit()
    {
        (_, double small, _) = Paint(Loop, 200, 400);
        (_, double large, _) = Paint(Loop, 400, 400);
        (_, double huge, _) = Paint(Loop, 4000, 4000);

        Assert.True(large > small);
        Assert.True(huge < 600, $"{huge}");
    }
}
