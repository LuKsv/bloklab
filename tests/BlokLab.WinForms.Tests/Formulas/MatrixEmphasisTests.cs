using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>An emphasised column and emphasised rows of a matrix are laid out as tinted rectangles behind the cells.</summary>
public sealed class MatrixEmphasisTests
{
    private static MathNode.Matrix Matrix(int? column, params int[] rows) =>
        new(
            new ValueList<ValueList<MathNode>>(Enumerable.Range(0, 3).Select(r => new ValueList<MathNode>([new MathNode.Number(r), new MathNode.Number(10 + r)]))),
            column,
            new ValueList<int>(rows));

    private static MathPrimitive.Tint[] Tints(MathNode node)
    {
        using var renderer = new MathNodeRenderer();
        return [.. renderer.Measure(node, 20F, block: true).Items.OfType<MathPrimitive.Tint>()];
    }

    [Fact]
    public void NoEmphasis_HasNoTint() => Assert.Empty(Tints(Matrix(null)));

    [Fact]
    public void AColumn_IsOneLightTintAsTallAsTheTable()
    {
        MathPrimitive.Tint tint = Assert.Single(Tints(Matrix(1)));

        Assert.False(tint.Strong);
        Assert.True(tint.Width > 0);
        Assert.True(tint.Height > 3 * 20F * 0.9F);
    }

    [Fact]
    public void Rows_AreStrongTintsOnTheirOwnLines()
    {
        MathPrimitive.Tint[] tints = Tints(Matrix(1, 1, 2));

        MathPrimitive.Tint[] rows = [.. tints.Where(tint => tint.Strong)];
        Assert.Equal(2, rows.Length);
        Assert.True(rows[0].Top < rows[1].Top);
        Assert.True(rows[0].Top + rows[0].Height <= rows[1].Top + 0.01F);
    }

    [Fact]
    public void AnEmphasisPastTheTable_IsIgnored() => Assert.Empty(Tints(Matrix(7, 9)));

    [Fact]
    public void TheTint_IsDrawnWithoutErrors()
    {
        using var renderer = new MathNodeRenderer();
        MathBox box = renderer.Measure(Matrix(1, 1), 20F, block: true);
        using var bitmap = new Bitmap((int)box.Width + 20, (int)box.Height + 20);
        using Graphics g = Graphics.FromImage(bitmap);

        renderer.Draw(g, box, new PointF(10, 10 + box.Ascent), Color.Black);

        Assert.NotEqual(Color.Empty, bitmap.GetPixel(bitmap.Width / 2, 10 + (int)box.Ascent));
    }
}
