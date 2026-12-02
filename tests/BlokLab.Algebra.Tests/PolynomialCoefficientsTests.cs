namespace BlokLab.Algebra.Tests;

public class PolynomialCoefficientsTests
{
    private static readonly Symbol X = new("x");
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol K = new("K");
    private static readonly Symbol S = Symbol.S;

    private static readonly Polynomial PX = Polynomial.Of(X);
    private static readonly Polynomial PG1 = Polynomial.Of(G1);
    private static readonly Polynomial PH1 = Polynomial.Of(H1);
    private static readonly Polynomial PK = Polynomial.Of(K);
    private static readonly Polynomial PS = Polynomial.Of(S);

    private static Polynomial C(BigRational value) => Polynomial.Constant(value);

    // One variable

    [Fact]
    public void CoefficientsIn_OneVariable_HighestPowerFirstWithZeroGaps()
    {
        // 2x^3 - x + 5
        Polynomial p = (2 * PX.Pow(3)) - PX + 5;

        Assert.Equal(3, p.Degree(X));
        Assert.Equal([C(2), Polynomial.Zero, C(-1), C(5)], p.CoefficientsIn(X));
        Assert.Equal(C(2), p.LeadingCoefficient(X));
        Assert.Equal(X, p.MainVariable);
    }

    [Fact]
    public void Degree_ConstantsAndZero()
    {
        Assert.Equal(0, Polynomial.Constant(7).Degree(X));
        Assert.Equal(0, PG1.Degree(X));
        Assert.Equal(-1, Polynomial.Zero.Degree(X));
        Assert.Empty(Polynomial.Zero.CoefficientsIn(X));
        Assert.Equal(Polynomial.Zero, Polynomial.Zero.LeadingCoefficient(X));
        Assert.Equal([C(7)], Polynomial.Constant(7).CoefficientsIn(X));
        Assert.Null(Polynomial.Constant(7).MainVariable);
        Assert.Null(Polynomial.Zero.MainVariable);
    }

    [Fact]
    public void FromCoefficients_OneVariable_BuildsPolynomial()
    {
        Polynomial p = Polynomial.FromCoefficients(S, [C(1), C(3), C(2)]);

        Assert.Equal(PS.Pow(2) + (3 * PS) + 2, p);
    }

    [Fact]
    public void FromCoefficients_LeadingZerosAndEmpty()
    {
        Assert.Equal(PS + 1, Polynomial.FromCoefficients(S, [Polynomial.Zero, Polynomial.Zero, C(1), C(1)]));
        Assert.Equal(Polynomial.Zero, Polynomial.FromCoefficients(S, []));
        Assert.Equal(Polynomial.Zero, Polynomial.FromCoefficients(S, [Polynomial.Zero]));
    }

    // Two and three variables

    [Fact]
    public void CoefficientsIn_TwoVariables_CoefficientsArePolynomialsInTheOther()
    {
        // G1^2*H1 + 3*G1*H1^2 - G1 + H1 + 4
        Polynomial p = (PG1.Pow(2) * PH1) + (3 * PG1 * PH1.Pow(2)) - PG1 + PH1 + 4;

        Assert.Equal([PH1, (3 * PH1.Pow(2)) - 1, PH1 + 4], p.CoefficientsIn(G1));
        Assert.Equal([3 * PG1, PG1.Pow(2) + 1, 4 - PG1], p.CoefficientsIn(H1));
        Assert.Equal(PH1, p.LeadingCoefficient(G1));
        Assert.Equal(3 * PG1, p.LeadingCoefficient(H1));
    }

    [Fact]
    public void CoefficientsIn_ThreeVariables_TransferFunctionDenominator()
    {
        // K*s^2 + (G1 + H1)*s + G1*H1*K
        Polynomial p = (PK * PS.Pow(2)) + ((PG1 + PH1) * PS) + (PG1 * PH1 * PK);

        Assert.Equal(2, p.Degree(S));
        Assert.Equal([PK, PG1 + PH1, PG1 * PH1 * PK], p.CoefficientsIn(S));
        Assert.Equal(PK, p.LeadingCoefficient(S));
        Assert.Equal(1, p.Degree(G1));
        Assert.Equal([PS + (PH1 * PK), (PK * PS.Pow(2)) + (PH1 * PS)], p.CoefficientsIn(G1));
    }

    [Fact]
    public void MainVariable_HighestDegreeWins()
    {
        Polynomial p = (PG1 * PH1.Pow(3)) + PS.Pow(2);

        Assert.Equal(H1, p.MainVariable);
    }

    [Fact]
    public void MainVariable_TieGoesToFirstInSymbolOrder()
    {
        Assert.Equal(G1, ((PG1 * PH1) + PS).MainVariable);
        Assert.Equal(H1, ((PH1 * PS) + PK).MainVariable);
        Assert.Equal(K, (PK.Pow(2) + PS.Pow(2)).MainVariable);
    }

    // Properties

    [Fact]
    public void FromCoefficients_OfCoefficientsIn_RoundTrips()
    {
        Property.ForAll(20261218, 300, r => (P: RandomPolynomial(r), X: Pool[r.Next(Pool.Length)]), c => c.P.Terms.Count, c =>
        {
            IReadOnlyList<Polynomial> coefficients = c.P.CoefficientsIn(c.X);

            Assert.Equal(c.P, Polynomial.FromCoefficients(c.X, coefficients));
            Assert.Equal(c.P.Degree(c.X) + 1, coefficients.Count);
            Assert.All(coefficients, coefficient => Assert.True(coefficient.Degree(c.X) <= 0, $"{c.X} occurs in coefficient {coefficient}"));
            if (!c.P.IsZero)
            {
                Assert.False(coefficients[0].IsZero);
            }
        });
    }

    [Fact]
    public void LeadingCoefficient_OfProduct_IsProductOfLeadingCoefficients()
    {
        Property.ForAll(20261219, 300, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), X: Pool[r.Next(Pool.Length)]), c => c.A.Terms.Count + c.B.Terms.Count, c =>
        {
            Polynomial product = c.A * c.B;

            Assert.Equal(c.A.LeadingCoefficient(c.X) * c.B.LeadingCoefficient(c.X), product.LeadingCoefficient(c.X));
            if (!product.IsZero)
            {
                Assert.Equal(c.A.Degree(c.X) + c.B.Degree(c.X), product.Degree(c.X));
            }
        });
    }

    [Fact]
    public void MainVariable_HasMaximalDegree()
    {
        Property.ForAll(20261220, 300, RandomPolynomial, p => p.Terms.Count, p =>
        {
            Symbol? main = p.MainVariable;
            if (main is null)
            {
                Assert.True(p.IsConstant);
                return;
            }

            Assert.All(p.Variables, v => Assert.True(p.Degree(v) <= p.Degree(main), $"{v} has a higher degree than {main} in {p}"));
            Assert.All(p.Variables.Where(v => p.Degree(v) == p.Degree(main)), v => Assert.True(SymbolOrder.Comparer.Compare(main, v) <= 0));
        });
    }

    // Generators

    private static readonly Symbol[] Pool = [G1, H1, K, S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 6)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 4)))),
             new BigRational(random.Next(-5, 6), random.Next(1, 3)))));
}
