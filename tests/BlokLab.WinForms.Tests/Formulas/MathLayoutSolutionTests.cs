using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;
using static BlokLab.WinForms.Formulas.MathPrimitive;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Boxes of the nodes a solution needs (WIN-003): chains of equalities, matrices, formulas fitted into blocks.</summary>
public class MathLayoutSolutionTests
{
    private const float Em = 20F;
    private const float Tolerance = 0.01F;
    private static readonly MathLayout Layout = new(new FakeMathFont());

    private static MathNode.Symbol S(string letter, string? sub = null) => new(letter, sub);

    private static void AssertSame(MathBox expected, MathBox actual)
    {
        Assert.Equal((expected.Width, expected.Ascent, expected.Descent), (actual.Width, actual.Ascent, actual.Descent));
        Assert.Equal(expected.Items, actual.Items);
    }

    private static MathNode N(int value) => new MathNode.Number(new BigRational(value));

    [Fact]
    public void ChainOfEqualities_HasEveryEqualsSignWithThickSpaces()
    {
        MathNode chain = MathNode.EquationOf(S("Y"), MathNode.ProductOf(S("G", "1"), S("U")), S("X"));

        MathBox box = Layout.Layout(chain, Em, block: true);

        TextRun[] equals = [.. box.Items.OfType<TextRun>().Where(t => t.Text == "=").OrderBy(t => t.X)];
        Assert.Equal(2, equals.Length);
        TextRun y = box.Items.OfType<TextRun>().Single(t => t.Text == "𝑌");
        TextRun x = box.Items.OfType<TextRun>().Single(t => t.Text == "𝑋");
        // 5/18 em on both sides of "=" (MathML operator dictionary), so the gaps around both signs are equal.
        Assert.Equal(y.X + y.Width + (5 * Em / 18), equals[0].X, Tolerance);
        Assert.Equal(equals[1].X + equals[1].Width + (5 * Em / 18), x.X, Tolerance);
        Assert.All(equals, e => Assert.Equal(0F, e.Baseline));
    }

    [Fact]
    public void Matrix_CellsInColumnsAndRows_InsideStretchedSquareBrackets()
    {
        MathNode matrix = new MathNode.Matrix(new ValueList<ValueList<MathNode>>(
        [
            new ValueList<MathNode>([N(1), S("G", "1")]),
            new ValueList<MathNode>([N(0), N(1)]),
        ]));

        MathBox box = Layout.Layout(matrix, Em, block: true);

        SquareBracket[] brackets = [.. box.Items.OfType<SquareBracket>()];
        Assert.Equal(2, brackets.Length);
        Assert.True(brackets[0].Opening);
        Assert.False(brackets[1].Opening);
        Assert.DoesNotContain(box.Items.OfType<TextRun>(), t => t.Text is "[" or "]");

        TextRun[] ones = [.. box.Items.OfType<TextRun>().Where(t => t.Text == "1" && t.Size == Em).OrderBy(t => t.Baseline).ThenBy(t => t.X)];
        TextRun zero = box.Items.OfType<TextRun>().Single(t => t.Text == "0");
        TextRun g = box.Items.OfType<TextRun>().Single(t => t.Text == "𝐺");
        // Rows: 1 and G₁ on the first baseline, 0 and 1 on a lower one.
        Assert.Equal(ones[0].Baseline, g.Baseline, Tolerance);
        Assert.Equal(zero.Baseline, ones[1].Baseline, Tolerance);
        Assert.True(zero.Baseline > g.Baseline + Em * 0.9F, "The second row is at least a line lower.");
        // Columns: the first column is centred above the 0, the second column starts after a 0.8 em gap.
        Assert.Equal(ones[0].X, zero.X, Tolerance);
        Assert.True(g.X >= zero.X + zero.Width + (0.8F * Em) - Tolerance);

        // The brackets cover both rows and the matrix is centred on the math axis.
        Assert.True(brackets[0].Top < g.Top && brackets[0].Bottom > zero.Bottom);
        float middle = (brackets[0].Top + brackets[0].Bottom) / 2;
        Assert.Equal(-MathLayout.AxisEm * Em, middle, 0.5F);
        Assert.Equal(-brackets[0].Top, box.Ascent, Tolerance);
    }

    [Fact]
    public void LayoutToFit_KeepsTheSizeWhenTheFormulaFits()
    {
        MathNode node = S("G", "1");

        MathBox fitted = Layout.LayoutToFit(node, new SizeF(200, 100), Em);

        AssertSame(Layout.Layout(node, Em), fitted);
    }

    [Fact]
    public void LayoutToFit_ShrinksAWideFormulaIntoTheBlock()
    {
        MathNode wide = new MathNode.Fraction(
            N(10),
            MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(N(2), S("s"))), MathNode.Plus(N(1))));
        MathBox full = Layout.Layout(wide, Em);
        SizeF block = new(full.Width * 0.6F, full.Height);

        MathBox fitted = Layout.LayoutToFit(wide, block, Em);

        Assert.True(fitted.Width <= block.Width + Tolerance, $"width {fitted.Width} > {block.Width}");
        Assert.True(fitted.Height <= block.Height + Tolerance);
        Assert.True(fitted.Width > block.Width * 0.8F, "The formula is not shrunk more than needed.");
    }

    [Fact]
    public void LayoutToFit_NeverGoesBelowTheMinimumSize()
    {
        MathNode node = MathNode.ProductOf(S("G", "1"), S("G", "2"), S("G", "3"), S("G", "4"));

        MathBox fitted = Layout.LayoutToFit(node, new SizeF(5, 5), Em, minimumSize: 8F);

        Assert.All(fitted.Items.OfType<TextRun>(), t => Assert.True(t.Size >= 8F * MathLayout.ScriptScale - Tolerance));
        AssertSame(Layout.Layout(node, 8F), fitted);
    }
}
