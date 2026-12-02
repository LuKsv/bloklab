using BlokLab.Algebra.Display;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class MathNodeTests
{
    private static MathNode G(int number) => FromSymbol(new BlokLab.Algebra.Symbol($"G{number}"));

    private static MathNode H(int number) => FromSymbol(new BlokLab.Algebra.Symbol($"H{number}"));

    private static MathNode N(long value) => FromNumber(value);

    // Building

    [Fact]
    public void Build_ClosedLoopFraction()
    {
        // G1/(1 + G1H1)
        MathNode node = new Fraction(G(1), SumOf(Plus(N(1)), Plus(ProductOf(G(1), H(1)))));

        Fraction fraction = Assert.IsType<Fraction>(node);
        Sum denominator = Assert.IsType<Sum>(fraction.Denominator);
        Assert.Equal(2, denominator.Terms.Count);
        Assert.False(denominator.Terms[1].Negative);
        Assert.Equal(2, Assert.IsType<Product>(denominator.Terms[1].Node).Factors.Count);
    }

    [Fact]
    public void Build_PowerGroupEquationTextRow()
    {
        MathNode s = FromSymbol(BlokLab.Algebra.Symbol.S);

        Power square = new(s, N(2));
        Group group = new(SumOf(Plus(s), Plus(N(1))));
        Equation equation = EquationOf(new Text("G_z"), group, square);
        Row row = RowOf(new Text("wynik:"), equation);

        Assert.Equal(3, equation.Sides.Count);
        Assert.Equal(2, row.Items.Count);
        Assert.Equal(s, square.Base);
        Assert.Equal("wynik:", Assert.IsType<Text>(row.Items[0]).Value);
    }

    [Fact]
    public void FromSymbol_NumberAndSubscriptBecomeSubscript()
    {
        Assert.Equal(new MathNode.Symbol("G", "1"), FromSymbol(new BlokLab.Algebra.Symbol("G1")));
        Assert.Equal(new MathNode.Symbol("H", "12"), FromSymbol(new BlokLab.Algebra.Symbol("H12")));
        Assert.Equal(new MathNode.Symbol("K", "p"), FromSymbol(new BlokLab.Algebra.Symbol("K_p")));
        Assert.Equal(new MathNode.Symbol("ω", "n"), FromSymbol(new BlokLab.Algebra.Symbol("ω_n")));
        Assert.Equal(new MathNode.Symbol("G", "z1"), FromSymbol(new BlokLab.Algebra.Symbol("G_z1")));
        Assert.Equal(new MathNode.Symbol("H", "2,a"), FromSymbol(new BlokLab.Algebra.Symbol("H2_a")));
        Assert.Equal(new MathNode.Symbol("s"), FromSymbol(BlokLab.Algebra.Symbol.S));
    }

    [Fact]
    public void FromNumber_NegativeBecomesNegatedTerm()
    {
        Assert.Equal(new Number(3), FromNumber(3));
        Assert.Equal(Negate(new Number(new BigRational(1, 2))), FromNumber(new BigRational(-1, 2)));
        Assert.Equal(new Number(new BigRational(1, 2), NumberStyle.Decimal), FromNumber(new BigRational(1, 2), NumberStyle.Decimal));
    }

    // Structural equality

    [Fact]
    public void Equality_IsStructural()
    {
        MathNode a = new Fraction(G(1), SumOf(Plus(N(1)), Minus(ProductOf(G(1), H(1)))));
        MathNode b = new Fraction(G(1), SumOf(Plus(N(1)), Minus(ProductOf(G(1), H(1)))));

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DistinguishesSignsOrderStyleAndKind()
    {
        Assert.NotEqual(SumOf(Plus(N(1)), Minus(G(1))), SumOf(Plus(N(1)), Plus(G(1))));
        Assert.NotEqual(ProductOf(G(1), G(2)), ProductOf(G(2), G(1)));
        Assert.NotEqual(new Number(new BigRational(1, 2)), new Number(new BigRational(1, 2), NumberStyle.Decimal));
        Assert.NotEqual<MathNode>(new Group(G(1)), G(1));
        Assert.NotEqual<MathNode>(new Fraction(G(1), G(2)), new Fraction(G(2), G(1)));
        Assert.NotEqual<MathNode>(new Text("G1"), G(1));
        Assert.NotEqual<MathNode>(new Power(G(1), N(2)), new Power(G(1), N(3)));
        Assert.NotEqual<MathNode>(RowOf(G(1), G(2)), ProductOf(G(1), G(2)));
    }

    [Fact]
    public void ValueList_EqualityAndHash()
    {
        var a = new ValueList<int>([1, 2, 3]);
        var b = new ValueList<int>(new List<int> { 1, 2, 3 });

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, new ValueList<int>([1, 2]));
        Assert.NotEqual(a, new ValueList<int>([3, 2, 1]));
        Assert.Equal(ValueList<int>.Empty, new ValueList<int>([]));
        Assert.Equal("[1, 2, 3]", a.ToString());
        Assert.Equal([1, 2, 3], a);
    }

    // Validation

    [Fact]
    public void Validation_RejectsInvalidNodes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Number(-1));
        Assert.Throws<ArgumentException>(() => new Number(new BigRational(1, 3), NumberStyle.Decimal));
        Assert.Throws<ArgumentException>(() => new MathNode.Symbol(""));
        Assert.Throws<ArgumentException>(() => new MathNode.Symbol("G", ""));
        Assert.Throws<ArgumentException>(() => SumOf());
        Assert.Throws<ArgumentException>(() => ProductOf(G(1)));
        Assert.Throws<ArgumentException>(() => EquationOf(G(1)));
        Assert.Throws<ArgumentNullException>(() => new Fraction(null!, G(1)));
        Assert.Throws<ArgumentNullException>(() => new Group(null!));
        Assert.Throws<ArgumentNullException>(() => Plus(null!));
    }

    [Fact]
    public void Decimal_AllowedForFiniteExpansions()
    {
        Assert.Equal(NumberStyle.Decimal, new Number(new BigRational(11, 4), NumberStyle.Decimal).Style);
        Assert.Equal(NumberStyle.Decimal, new Number(new BigRational(7, 40), NumberStyle.Decimal).Style);
        Assert.Equal(NumberStyle.Decimal, new Number(5, NumberStyle.Decimal).Style);
    }
}
