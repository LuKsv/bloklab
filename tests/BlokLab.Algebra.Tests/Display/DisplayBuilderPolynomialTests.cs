using BlokLab.Algebra.Display;
using static BlokLab.Algebra.Display.MathNode;

namespace BlokLab.Algebra.Tests.Display;

public class DisplayBuilderPolynomialTests
{
    private static readonly Polynomial PS = Polynomial.Of(BlokLab.Algebra.Symbol.S);
    private static readonly Polynomial PG1 = P("G1");
    private static readonly Polynomial PG2 = P("G2");
    private static readonly Polynomial PH1 = P("H1");
    private static readonly Polynomial PH2 = P("H2");
    private static readonly Polynomial PT = P("T");
    private static readonly Polynomial PT1 = P("T1");
    private static readonly Polynomial PT2 = P("T2");
    private static readonly Polynomial PK = P("K");

    private static Polynomial P(string name) => Polynomial.Of(new BlokLab.Algebra.Symbol(name));

    private static string Show(Polynomial p) => DisplayText.Render(DisplayBuilder.FromPolynomial(p));

    // Examples from the plan

    [Fact]
    public void Symbolic_ConstantThenIncreasingDegree_FromUnorderedInput()
    {
        // Built in a different order: G1G2H1 + G2H2 + 1.
        Polynomial p = (PG1 * PG2 * PH1) + (PH2 * PG2) + 1;

        Assert.Equal("1 + G2H2 + G1G2H1", Show(p));
    }

    [Fact]
    public void InS_DecreasingPowers()
    {
        Assert.Equal("s^3 + 3s^2 + 2s + 5", Show(PS.Pow(3) + (3 * PS.Pow(2)) + (2 * PS) + 5));
    }

    [Fact]
    public void InS_SymbolicCoefficient()
    {
        Assert.Equal("Ts + 1", Show((PT * PS) + 1));
    }

    [Fact]
    public void InS_SumCoefficientInParentheses()
    {
        Assert.Equal("(T1 + T2)s + 1", Show(((PT1 + PT2) * PS) + 1));
    }

    [Fact]
    public void Symbolic_MinusAsSubtraction()
    {
        Assert.Equal("1 − G1G2H1", Show(1 - (PG1 * PG2 * PH1)));
    }

    // Structure

    [Fact]
    public void Structure_SumCoefficient()
    {
        MathNode node = DisplayBuilder.FromPolynomial(((PT1 + PT2) * PS) + 1);

        Sum sum = Assert.IsType<Sum>(node);
        Product first = Assert.IsType<Product>(sum.Terms[0].Node);
        Group group = Assert.IsType<Group>(first.Factors[0]);
        Assert.Equal(SumOf(Plus(new MathNode.Symbol("T", "1")), Plus(new MathNode.Symbol("T", "2"))), group.Inner);
        Assert.Equal(new MathNode.Symbol("s"), first.Factors[1]);
        Assert.Equal(Plus(new Number(1)), sum.Terms[1]);
    }

    [Fact]
    public void Structure_PowersAndCoefficients()
    {
        Assert.Equal(new Power(new MathNode.Symbol("s"), new Number(2)), DisplayBuilder.FromPolynomial(PS.Pow(2)));
        Assert.Equal(ProductOf(new Number(3), new MathNode.Symbol("G", "1")), DisplayBuilder.FromPolynomial(3 * PG1));
        Assert.Equal(new MathNode.Symbol("K"), DisplayBuilder.FromPolynomial(PK));
    }

    // More cases

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "7")]
    [InlineData(2, "−7")]
    [InlineData(3, "−G1")]
    [InlineData(4, "1/2G1")]
    public void Constants_And_SingleTerms(int caseIndex, string expected)
    {
        Polynomial[] cases = [Polynomial.Zero, Polynomial.Constant(7), Polynomial.Constant(-7), -PG1, new BigRational(1, 2) * PG1];

        Assert.Equal(expected, Show(cases[caseIndex]));
    }

    [Fact]
    public void Symbolic_DegreeOrderAndPowers()
    {
        Assert.Equal("1 + G1H1 + G2H1", Show((PG2 * PH1) + (PG1 * PH1) + 1));
        Assert.Equal("G1 − G1H1", Show(PG1 - (PG1 * PH1)));
        Assert.Equal("1 + 2G1 + G1^2", Show((PG1 + 1).Pow(2)));
        Assert.Equal("−1 + G1H1", Show((PG1 * PH1) - 1));
    }

    [Fact]
    public void InS_NegativeAndMixedCoefficients()
    {
        Assert.Equal("s^2 − s + 2", Show(PS.Pow(2) - PS + 2));
        Assert.Equal("−s^2 + 4", Show(4 - PS.Pow(2)));
        Assert.Equal("Ks^2 + s", Show((PK * PS.Pow(2)) + PS));
        Assert.Equal("s^2 − (T1 + T2)s + 1", Show(PS.Pow(2) - ((PT1 + PT2) * PS) + 1));
        Assert.Equal("(1 − K)s + 1", Show(((1 - PK) * PS) + 1));
        Assert.Equal("s + 1 + K", Show(PS + PK + 1));
    }

    [Fact]
    public void InS_TermsWithoutS_ComeLastInSymbolicOrder()
    {
        // K s^2 + (G1 + H1) s + 1 + G1H1K
        Polynomial p = (PK * PS.Pow(2)) + ((PG1 + PH1) * PS) + 1 + (PG1 * PH1 * PK);

        Assert.Equal("Ks^2 + (G1 + H1)s + 1 + G1H1K", Show(p));
    }

    [Fact]
    public void InS_SecondOrderSystem()
    {
        Polynomial wn = P("ω_n");
        Polynomial zeta = P("ζ");

        Assert.Equal("s^2 + 2ζω_ns + ω_n^2", Show(PS.Pow(2) + (2 * zeta * wn * PS) + wn.Pow(2)));
    }
}
