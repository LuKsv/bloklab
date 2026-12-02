namespace BlokLab.Algebra.Tests;

public class PolynomialTests
{
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol G2 = new("G2");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol K = new("K");

    private static Monomial M(params (Symbol Symbol, int Exponent)[] factors) => Monomial.FromFactors(factors);

    private static (Monomial, BigRational) T(BigRational coefficient, params (Symbol Symbol, int Exponent)[] factors) =>
        (M(factors), coefficient);

    [Fact]
    public void Zero_HasNoTerms()
    {
        Assert.True(Polynomial.Zero.IsZero);
        Assert.True(Polynomial.Zero.IsConstant);
        Assert.Empty(Polynomial.Zero.Terms);
        Assert.Empty(Polynomial.Zero.Variables);
        Assert.Equal("0", Polynomial.Zero.ToString());
    }

    [Fact]
    public void One_IsConstantOne()
    {
        Assert.False(Polynomial.One.IsZero);
        Assert.True(Polynomial.One.IsConstant);
        Assert.Equal([(Monomial.One, BigRational.One)], Polynomial.One.Terms);
        Assert.Equal("1", Polynomial.One.ToString());
    }

    [Fact]
    public void Constant_NonZero_IsSingleConstantTerm()
    {
        Polynomial p = Polynomial.Constant(new BigRational(-3, 4));

        Assert.True(p.IsConstant);
        Assert.Equal([(Monomial.One, new BigRational(-3, 4))], p.Terms);
        Assert.Equal("-3/4", p.ToString());
    }

    [Fact]
    public void Constant_Zero_IsZero()
    {
        Assert.Equal(Polynomial.Zero, Polynomial.Constant(BigRational.Zero));
        Assert.True(Polynomial.Constant(0).IsZero);
    }

    [Fact]
    public void Of_Symbol_IsSingleTermWithCoefficientOne()
    {
        Polynomial p = Polynomial.Of(G1);

        Assert.False(p.IsConstant);
        Assert.Equal([(Monomial.Of(G1), BigRational.One)], p.Terms);
        Assert.Equal([G1], p.Variables);
        Assert.Equal("G1", p.ToString());
    }

    [Fact]
    public void FromTerms_SortsTermsByMonomialOrder()
    {
        Polynomial p = Polynomial.FromTerms([T(5, (G1, 1), (H1, 1)), T(1), T(-2, (G1, 2)), T(3, (H1, 1)), T(4, (G1, 1))]);

        Assert.Equal(
            [M(), M((G1, 1)), M((H1, 1)), M((G1, 2)), M((G1, 1), (H1, 1))],
            p.Terms.Select(t => t.Monomial));
        Assert.Equal("1 + 4*G1 + 3*H1 - 2*G1^2 + 5*G1*H1", p.ToString());
    }

    [Fact]
    public void FromTerms_EqualMonomials_AreCombined()
    {
        Polynomial p = Polynomial.FromTerms([T(2, (G1, 1)), T(new BigRational(1, 2), (G1, 1)), T(1)]);

        Assert.Equal([(Monomial.One, BigRational.One), (Monomial.Of(G1), new BigRational(5, 2))], p.Terms);
    }

    [Fact]
    public void FromTerms_CancellingTerms_AreDropped()
    {
        Polynomial p = Polynomial.FromTerms([T(2, (G1, 1)), T(7), T(-2, (G1, 1)), T(0, (H1, 1))]);

        Assert.Equal(Polynomial.Constant(7), p);
        Assert.True(p.IsConstant);
        Assert.Empty(p.Variables);
    }

    [Fact]
    public void FromTerms_AllCancel_IsZero()
    {
        Polynomial p = Polynomial.FromTerms([T(1, (G1, 1)), T(-1, (G1, 1))]);

        Assert.True(p.IsZero);
        Assert.Equal(Polynomial.Zero, p);
    }

    [Fact]
    public void FromTerms_Empty_IsZero()
    {
        Assert.Equal(Polynomial.Zero, Polynomial.FromTerms([]));
    }

    [Fact]
    public void Variables_AreDistinctAndSortedBySymbolOrder()
    {
        Polynomial p = Polynomial.FromTerms([T(1, (Symbol.S, 2)), T(1, (K, 1), (H1, 1)), T(1, (G2, 1), (H1, 2)), T(3)]);

        Assert.Equal([G2, H1, K, Symbol.S], p.Variables);
    }

    [Fact]
    public void ToString_NegativeCoefficients_UseMinus()
    {
        Polynomial p = Polynomial.FromTerms([T(-1, (G1, 1)), T(new BigRational(-1, 2), (G1, 2), (H1, 1)), T(-1)]);

        Assert.Equal("-1 - G1 - 1/2*G1^2*H1", p.ToString());
    }

    [Fact]
    public void Equality_SameTermsInAnyOrder_EqualWithEqualHash()
    {
        (Monomial, BigRational)[] terms = [T(1), T(2, (G1, 1)), T(-3, (H1, 2)), T(new BigRational(1, 3), (G1, 1), (K, 1)), T(5, (Symbol.S, 3))];
        var random = new Random(3);
        Polynomial expected = Polynomial.FromTerms(terms);

        for (int i = 0; i < 50; i++)
        {
            // Shuffle and also split some coefficients into two parts, which must be added back together.
            List<(Monomial, BigRational)> shuffled = [.. terms
                .SelectMany(t => random.Next(2) == 0 ? [t] : new[] { (t.Item1, t.Item2 - 1), (t.Item1, BigRational.One) })
                .OrderBy(_ => random.Next())];

            Polynomial p = Polynomial.FromTerms(shuffled);

            Assert.Equal(expected, p);
            Assert.True(expected == p);
            Assert.Equal(expected.GetHashCode(), p.GetHashCode());
        }
    }

    [Fact]
    public void Equality_DifferentPolynomials_NotEqual()
    {
        Polynomial p = Polynomial.FromTerms([T(1), T(2, (G1, 1))]);

        Assert.NotEqual(p, Polynomial.FromTerms([T(1), T(3, (G1, 1))]));
        Assert.NotEqual(p, Polynomial.FromTerms([T(1), T(2, (G2, 1))]));
        Assert.NotEqual(p, Polynomial.FromTerms([T(2, (G1, 1))]));
        Assert.True(p != Polynomial.Zero);
        Assert.False(p.Equals(null));
        Assert.False(p.Equals((object)"1 + 2*G1"));
    }

    [Fact]
    public void Equality_InHashSet_CollapsesEqualPolynomials()
    {
        var set = new HashSet<Polynomial>
        {
            Polynomial.FromTerms([T(1), T(1, (G1, 1))]),
            Polynomial.FromTerms([T(1, (G1, 1)), T(1)]),
            Polynomial.FromTerms([T(2, (G1, 1)), T(1), T(-1, (G1, 1))]),
            Polynomial.One,
        };

        Assert.Equal(2, set.Count);
    }

    [Fact]
    public void FromTerms_RandomTerms_KeepInvariants()
    {
        Monomial[] pool = [M(), M((G1, 1)), M((H1, 1)), M((G1, 2)), M((G1, 1), (H1, 1)), M((Symbol.S, 1)), M((K, 1), (Symbol.S, 2))];

        Property.ForAll(20261209, 300, r => Enumerable.Range(0, r.Next(0, 8)).Select(_ => (pool[r.Next(pool.Length)], (BigRational)r.Next(-3, 4))).ToArray(), terms => terms.Length, terms =>
        {
            Polynomial p = Polynomial.FromTerms(terms);

            // Sorted, distinct monomials, no zero coefficients.
            for (int i = 1; i < p.Terms.Count; i++)
            {
                Assert.True(p.Terms[i - 1].Monomial.CompareTo(p.Terms[i].Monomial) < 0, $"Terms of {p} are not strictly sorted.");
            }

            Assert.DoesNotContain(p.Terms, t => t.Coefficient.IsZero);

            // Each coefficient is the sum of the given coefficients for that monomial.
            foreach (Monomial m in pool)
            {
                BigRational expected = terms.Where(t => t.Item1 == m).Aggregate(BigRational.Zero, (sum, t) => sum + t.Item2);
                BigRational actual = p.Terms.Where(t => t.Monomial == m).Select(t => t.Coefficient).SingleOrDefault();
                Assert.Equal(expected, actual);
            }

            // Order of the input does not matter.
            Assert.Equal(p, Polynomial.FromTerms(terms.Reverse()));
        });
    }
}
