using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

/// <summary>A chain of equalities with the equals signs in one column (LAL-007).</summary>
public class AlignedChainTests
{
    private static MathNode N(long value) => new MathNode.Number(new BigRational(value));

    private static MathNode Sym(string letter, string? subscript = null) => new MathNode.Symbol(letter, subscript);

    private static MathNode Chain() =>
        DisplayBuilder.ChainOf(Sym("y"), MathNode.SumOf(MathNode.Plus(N(2)), MathNode.Plus(N(3))), N(5));

    [Fact]
    public void ChainOf_BuildsTheFirstRowWithALeftSide_AndContinuationRows()
    {
        var chain = Assert.IsType<MathNode.AlignedChain>(Chain());

        Assert.Equal(2, chain.Rows.Count);
        Assert.Equal(Sym("y"), chain.Rows[0].Left);
        Assert.Null(chain.Rows[1].Left);
        Assert.Equal(N(5), chain.Rows[1].Right);
    }

    [Fact]
    public void Text_AlignsTheEqualsSigns()
    {
        MathNode chain = DisplayBuilder.ChainOf(Sym("y", "wy"), N(1), N(2));

        Assert.Equal("y_wy = 1\n     = 2", TextFormatter.Format(chain));
    }

    [Fact]
    public void Unicode_AlignsTheEqualsSigns()
    {
        MathNode chain = DisplayBuilder.ChainOf(MathNode.RowOf(Sym("F"), new MathNode.Group(Sym("s"))), N(1), N(2));

        Assert.Equal("F (s) = 1\n      = 2", UnicodeFormatter.Format(chain));
    }

    [Fact]
    public void Latex_UsesAnAlignedEnvironment()
    {
        Assert.Equal(@"\begin{aligned}y &= 2 + 3 \\  &= 5\end{aligned}", LatexFormatter.Format(Chain()));
    }

    [Fact]
    public void MathML_IsATwoColumnTable()
    {
        string markup = MathMLFormatter.Format(Chain());

        Assert.Equal(
            "<math xmlns=\"http://www.w3.org/1998/Math/MathML\"><mtable columnalign=\"right left\">"
            + "<mtr><mtd><mi>y</mi></mtd><mtd><mrow><mo>=</mo><mrow><mn>2</mn><mo>+</mo><mn>3</mn></mrow></mrow></mtd></mtr>"
            + "<mtr><mtd><mrow /></mtd><mtd><mrow><mo>=</mo><mn>5</mn></mrow></mtd></mtr></mtable></math>",
            markup);
    }

    [Fact]
    public void SingleRow_IsAnOrdinaryEquation()
    {
        MathNode chain = DisplayBuilder.ChainOf(Sym("y"), N(5));

        Assert.Equal("y = 5", TextFormatter.Format(chain));
        Assert.Equal("y = 5", UnicodeFormatter.Format(chain));
    }

    [Fact]
    public void Validation()
    {
        Assert.Throws<ArgumentException>(() => DisplayBuilder.ChainOf(Sym("y")));
        Assert.Throws<ArgumentException>(() => new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>([])));
        Assert.Throws<ArgumentException>(() => new MathNode.AlignedChain(new ValueList<MathNode.AlignedRow>(
            [new MathNode.AlignedRow(Sym("a"), N(1)), new MathNode.AlignedRow(Sym("b"), N(2))])));
        Assert.Throws<ArgumentNullException>(() => new MathNode.AlignedRow(null, null!));
    }
}
