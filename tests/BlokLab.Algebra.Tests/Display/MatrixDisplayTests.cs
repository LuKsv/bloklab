using System.Xml.Linq;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

public sealed class MatrixDisplayTests
{
    [Fact]
    public void Format_TwoByTwoMatrix_UsesAllDisplayFormats()
    {
        MathNode.Matrix matrix = Matrix(
            [new MathNode.Number(1), new MathNode.Symbol("G", "1")],
            [new MathNode.Symbol("H", "1"), new MathNode.Number(0)]);

        Assert.Equal("⎡1   G₁⎤\n⎣H₁  0⎦", UnicodeFormatter.Format(matrix));
        Assert.Equal(@"\begin{pmatrix}1 & G_{1} \\ H_{1} & 0\end{pmatrix}", LatexFormatter.Format(matrix));
        AssertMathMlShape(matrix, expectedRows: 2, expectedCellsPerRow: 2);
    }

    [Fact]
    public void Format_ThreeByThreeMatrix_UsesAllDisplayFormats()
    {
        MathNode.Matrix matrix = Matrix(
            [new MathNode.Number(1), new MathNode.Number(2), new MathNode.Number(3)],
            [new MathNode.Symbol("G", "1"), new MathNode.Symbol("H", "1"), new MathNode.Symbol("U")],
            [new MathNode.Number(0), new MathNode.Number(1), new MathNode.Number(1)]);

        Assert.Equal(
            "⎡1   2   3⎤\n⎢G₁  H₁  U⎥\n⎣0   1   1⎦",
            UnicodeFormatter.Format(matrix));
        Assert.Equal(@"\begin{pmatrix}1 & 2 & 3 \\ G_{1} & H_{1} & U \\ 0 & 1 & 1\end{pmatrix}", LatexFormatter.Format(matrix));
        AssertMathMlShape(matrix, expectedRows: 3, expectedCellsPerRow: 3);
    }

    [Fact]
    public void Constructor_RejectsEmptyAndRaggedMatrices()
    {
        Assert.Throws<ArgumentException>(() => new MathNode.Matrix(ValueList<ValueList<MathNode>>.Empty));
        Assert.Throws<ArgumentException>(() => Matrix([new MathNode.Number(1)], [new MathNode.Number(1), new MathNode.Number(2)]));
        Assert.Throws<ArgumentException>(() => Matrix([]));
    }

    private static MathNode.Matrix Matrix(params MathNode[][] rows) =>
        new(new ValueList<ValueList<MathNode>>(rows.Select(row => new ValueList<MathNode>(row))));

    private static void AssertMathMlShape(MathNode.Matrix matrix, int expectedRows, int expectedCellsPerRow)
    {
        XDocument document = XDocument.Parse(MathMLFormatter.Format(matrix));
        XNamespace ns = MathMLFormatter.Namespace;
        XElement table = Assert.Single(document.Descendants(ns + "mtable"));
        XElement[] rows = [.. table.Elements(ns + "mtr")];

        Assert.Equal(expectedRows, rows.Length);
        Assert.All(rows, row => Assert.Equal(expectedCellsPerRow, row.Elements(ns + "mtd").Count()));
    }

    [Fact]
    public void Emphasis_IsWrittenAsDataAttributes_AndSurvivesNumberFormatting()
    {
        var matrix = new MathNode.Matrix(
            new ValueList<ValueList<MathNode>>([new ValueList<MathNode>([new MathNode.Number(1), new MathNode.Number(2)])]),
            EmphasisColumn: 1,
            EmphasisRows: new ValueList<int>([0, 2]));

        XElement table = Assert.Single(XDocument.Parse(MathMLFormatter.Format(matrix)).Descendants(MathMLFormatter.Namespace + "mtable"));

        Assert.Equal("1", table.Attribute("data-emphasis-column")?.Value);
        Assert.Equal("0,2", table.Attribute("data-emphasis-rows")?.Value);
        Assert.Null(XDocument.Parse(MathMLFormatter.Format(Matrix([new MathNode.Number(1)]))).Descendants(MathMLFormatter.Namespace + "mtable").Single().Attribute("data-emphasis-column"));
        var rewritten = Assert.IsType<MathNode.Matrix>(NumberFormat.Decimals().Apply(matrix));
        Assert.Equal(1, rewritten.EmphasisColumn);
        Assert.Equal([0, 2], rewritten.EmphasisRows);
    }
}
