namespace BlokLab.Algebra.Tests;

public class MonomialTests
{
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol G2 = new("G2");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol K = new("K");

    private static Monomial M(params (Symbol Symbol, int Exponent)[] factors) => Monomial.FromFactors(factors);

    [Fact]
    public void Multiply_SameSymbol_AddsExponents()
    {
        Monomial square = Monomial.Of(G1) * Monomial.Of(G1);

        Assert.Equal(Monomial.Of(G1, 2), square);
        Assert.Equal(2, square.DegreeOf(G1));
        Assert.Equal("G1^2", square.ToString());
    }

    [Fact]
    public void Multiply_DifferentSymbols_KeepsSymbolOrder()
    {
        Monomial product = Monomial.Of(H1) * Monomial.Of(K) * Monomial.Of(G2) * Monomial.Of(G1, 3);

        Assert.Equal([(G1, 3), (G2, 1), (H1, 1), (K, 1)], product.Factors);
        Assert.Equal("G1^3*G2*H1*K", product.ToString());
        Assert.Equal(6, product.Degree);
    }

    [Fact]
    public void Multiply_ByOne_ReturnsSame()
    {
        Monomial m = M((G1, 2), (H1, 1));

        Assert.Equal(m, m * Monomial.One);
        Assert.Equal(m, Monomial.One * m);
        Assert.Equal(Monomial.One, Monomial.One * Monomial.One);
    }

    [Fact]
    public void TryDivide_DivisibleMonomial_ReturnsQuotient()
    {
        Assert.True(M((G1, 2), (H1, 1)).TryDivide(Monomial.Of(G1), out Monomial? quotient));

        Assert.Equal(M((G1, 1), (H1, 1)), quotient);
    }

    [Fact]
    public void TryDivide_SymbolMissing_ReturnsFalse()
    {
        Assert.False(Monomial.Of(G1).TryDivide(Monomial.Of(H1), out Monomial? quotient));
        Assert.Null(quotient);
    }

    [Theory]
    [InlineData("G1^1", "G1^2")]
    [InlineData("G2^1", "G1^1")]
    [InlineData("G1^1*K^1", "G1^1*H1^1")]
    [InlineData("1", "K^1")]
    public void TryDivide_NotDivisible_ReturnsFalse(string dividend, string divisor)
    {
        Assert.False(Parse(dividend).TryDivide(Parse(divisor), out _));
    }

    [Fact]
    public void TryDivide_BySelfAndByOne_GivesOneAndSelf()
    {
        Monomial m = M((G1, 2), (H1, 3));

        Assert.True(m.TryDivide(m, out Monomial? byself));
        Assert.True(m.TryDivide(Monomial.One, out Monomial? byOne));

        Assert.Equal(Monomial.One, byself);
        Assert.True(byself.IsOne);
        Assert.Equal(m, byOne);
    }

    [Fact]
    public void Gcd_TakesSmallerExponentsOfCommonSymbols()
    {
        Monomial gcd = Monomial.Gcd(M((G1, 2), (H1, 1)), M((G1, 1), (H1, 3)));

        Assert.Equal(M((G1, 1), (H1, 1)), gcd);
    }

    [Fact]
    public void Gcd_NoCommonSymbols_IsOne()
    {
        Assert.Equal(Monomial.One, Monomial.Gcd(Monomial.Of(G1), Monomial.Of(H1, 2)));
        Assert.Equal(Monomial.One, Monomial.Gcd(Monomial.One, Monomial.Of(H1)));
    }

    [Fact]
    public void Degree_And_DegreeOf_CountExponents()
    {
        Monomial m = M((G1, 2), (H1, 1), (K, 4));

        Assert.Equal(7, m.Degree);
        Assert.Equal(2, m.DegreeOf(G1));
        Assert.Equal(0, m.DegreeOf(G2));
        Assert.Equal(0, Monomial.One.Degree);
        Assert.Equal("1", Monomial.One.ToString());
    }

    [Fact]
    public void FromFactors_RepeatedAndZeroExponents_AreCombinedAndDropped()
    {
        Monomial m = M((H1, 1), (G1, 1), (H1, 2), (K, 0));

        Assert.Equal([(G1, 1), (H1, 3)], m.Factors);
    }

    [Fact]
    public void FromFactors_NegativeExponent_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => M((G1, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Monomial.Of(G1, -2));
        Assert.Equal(Monomial.One, Monomial.Of(G1, 0));
    }

    [Fact]
    public void Equality_SameFactors_EqualWithEqualHash()
    {
        Monomial a = M((G1, 1), (H1, 2));
        Monomial b = Monomial.Of(H1) * Monomial.Of(G1) * Monomial.Of(H1);

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, M((G1, 2), (H1, 1)));
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void Order_ByDegreeThenSymbols()
    {
        List<Monomial> sorted =
        [
            Parse("H1^1"), Parse("G1^1*G2^1"), Parse("1"), Parse("G1^2"), Parse("G1^1*G2^1*H1^1"),
            Parse("G2^2"), Parse("G1^1"), Parse("G1^1*H1^1"), Parse("K^1"),
        ];

        sorted.Sort();

        Assert.Equal(
            ["1", "G1", "H1", "K", "G1^2", "G1*G2", "G1*H1", "G2^2", "G1*G2*H1"],
            sorted.Select(m => m.ToString()));
    }

    [Fact]
    public void Order_SortingShuffledList_IsDeterministic()
    {
        var random = new Random(11);
        List<Monomial> expected = [.. Enumerable.Range(0, 40).Select(_ => RandomMonomial(random)).Distinct().Order()];

        for (int i = 0; i < 20; i++)
        {
            List<Monomial> shuffled = [.. expected.OrderBy(_ => random.Next())];
            shuffled.Sort();
            Assert.Equal(expected, shuffled);
        }
    }

    // Properties

    [Fact]
    public void Multiply_IsCommutativeAndAssociative()
    {
        Property.ForAll(20261206, 500, r => (A: RandomMonomial(r), B: RandomMonomial(r), C: RandomMonomial(r)), c => c.A.Degree + c.B.Degree + c.C.Degree, c =>
        {
            Assert.Equal(c.A * c.B, c.B * c.A);
            Assert.Equal((c.A * c.B) * c.C, c.A * (c.B * c.C));
            Assert.Equal(c.A.Degree + c.B.Degree, (c.A * c.B).Degree);
        });
    }

    [Fact]
    public void Divide_UndoesMultiply_AndGcdDividesBoth()
    {
        Property.ForAll(20261207, 500, r => (A: RandomMonomial(r), B: RandomMonomial(r)), c => c.A.Degree + c.B.Degree, c =>
        {
            Assert.True((c.A * c.B).TryDivide(c.B, out Monomial? quotient));
            Assert.Equal(c.A, quotient);

            Monomial gcd = Monomial.Gcd(c.A, c.B);
            Assert.True(c.A.TryDivide(gcd, out Monomial? restA));
            Assert.True(c.B.TryDivide(gcd, out Monomial? restB));
            Assert.Equal(Monomial.One, Monomial.Gcd(restA, restB));
            Assert.Equal(gcd, Monomial.Gcd(c.B, c.A));
        });
    }

    [Fact]
    public void Order_IsTotal_Transitive_AndCompatibleWithMultiplication()
    {
        Property.ForAll(20261208, 500, r => (A: RandomMonomial(r), B: RandomMonomial(r), C: RandomMonomial(r)), c => c.A.Degree + c.B.Degree + c.C.Degree, c =>
        {
            int ab = Math.Sign(c.A.CompareTo(c.B));
            Assert.Equal(-ab, Math.Sign(c.B.CompareTo(c.A)));
            Assert.Equal(c.A == c.B, ab == 0);

            if (ab <= 0 && c.B.CompareTo(c.C) <= 0)
            {
                Assert.True(c.A.CompareTo(c.C) <= 0, $"{c.A} <= {c.B} <= {c.C} but not {c.A} <= {c.C}");
            }

            // A monomial order: multiplying both sides by the same monomial keeps the order.
            Assert.Equal(ab, Math.Sign((c.A * c.C).CompareTo(c.B * c.C)));
        });
    }

    // Helpers

    private static readonly Symbol[] Pool = [G1, G2, H1, K, new("K_p"), Symbol.S];

    private static Monomial RandomMonomial(Random random) =>
        Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 4)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(0, 3))));

    // "G1^2*H1^1" or "1"
    private static Monomial Parse(string text) =>
        text == "1"
            ? Monomial.One
            : Monomial.FromFactors(text.Split('*').Select(part =>
            {
                string[] pieces = part.Split('^');
                return (new Symbol(pieces[0]), int.Parse(pieces[1], System.Globalization.CultureInfo.InvariantCulture));
            }));
}
