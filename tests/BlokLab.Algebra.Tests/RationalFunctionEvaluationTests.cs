namespace BlokLab.Algebra.Tests;

public class RationalFunctionEvaluationTests
{
    private static readonly Symbol SymS = Symbol.S;
    private static readonly Symbol SymG1 = new("G1");
    private static readonly Symbol SymG2 = new("G2");
    private static readonly Symbol SymH1 = new("H1");

    private static readonly RationalFunction S = RationalFunction.Of(SymS);
    private static readonly RationalFunction G1 = RationalFunction.Of(SymG1);
    private static readonly RationalFunction G2 = RationalFunction.Of(SymG2);
    private static readonly RationalFunction H1 = RationalFunction.Of(SymH1);

    private static BigRational R(long numerator, long denominator = 1) => new(numerator, denominator);

    // Example from the plan

    [Fact]
    public void SubstituteAll_ClosedLoopWithNumericBlocks()
    {
        RationalFunction closed = G1 * G2 / (1 + (G1 * G2));

        RationalFunction result = closed.SubstituteAll(new Dictionary<Symbol, RationalFunction>
        {
            [SymG1] = 1 / (S + 1),
            [SymG2] = 2 / S,
        });

        Assert.Equal(2 / (S.Pow(2) + S + 2), result);
    }

    // Evaluate

    [Fact]
    public void Evaluate_Exact()
    {
        RationalFunction f = G1 / (1 + (G1 * H1));

        BigRational value = f.Evaluate(new Dictionary<Symbol, BigRational> { [SymG1] = R(1, 2), [SymH1] = R(3) });

        Assert.Equal(R(1, 5), value);
    }

    [Fact]
    public void Evaluate_ZeroDenominator_Throws()
    {
        RationalFunction f = 1 / (S - 2);

        Assert.Throws<DivideByZeroException>(() => f.Evaluate(new Dictionary<Symbol, BigRational> { [SymS] = R(2) }));
    }

    [Fact]
    public void Evaluate_MissingSymbol_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => (G1 / H1).Evaluate(new Dictionary<Symbol, BigRational> { [SymG1] = R(1) }));
    }

    [Fact]
    public void Evaluate_Constant_NeedsNoValues()
    {
        Assert.Equal(R(-3, 4), RationalFunction.Constant(R(-3, 4)).Evaluate(new Dictionary<Symbol, BigRational>()));
    }

    // Substitute

    [Fact]
    public void Substitute_OneSymbol()
    {
        // G1/(1 + G1 H1) with G1 = K/s, K left symbolic: K/(s + K H1)
        RationalFunction k = RationalFunction.Of(new Symbol("K"));

        Assert.Equal(k / (S + (k * H1)), (G1 / (1 + (G1 * H1))).Substitute(SymG1, k / S));
    }

    [Fact]
    public void Substitute_SymbolNotPresent_ReturnsSameFunction()
    {
        RationalFunction f = G1 / (1 + G1);

        Assert.Equal(f, f.Substitute(SymH1, S + 1));
    }

    [Fact]
    public void SubstituteAll_IsSimultaneous()
    {
        // Swap G1 and G2: G1/G2 -> G2/G1.
        RationalFunction swapped = (G1 / G2).SubstituteAll(new Dictionary<Symbol, RationalFunction> { [SymG1] = G2, [SymG2] = G1 });

        Assert.Equal(G2 / G1, swapped);
    }

    [Fact]
    public void SubstituteAll_NumbersEverywhere_GivesConstant()
    {
        RationalFunction f = G1 * G2 / (1 + (G1 * G2 * H1));

        RationalFunction value = f.SubstituteAll(new Dictionary<Symbol, RationalFunction> { [SymG1] = 2, [SymG2] = R(1, 3), [SymH1] = 3 });

        Assert.Equal(RationalFunction.Constant(R(2, 9)), value);
    }

    [Fact]
    public void SubstituteAll_DenominatorBecomesZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => (1 / (1 - G1)).Substitute(SymG1, 1));
    }

    // Equivalence

    [Fact]
    public void IsEquivalent_And_ProbablyEqual_Examples()
    {
        RationalFunction a = 1 / (S + 1);
        RationalFunction b = (S + 2) / ((S + 1) * (S + 2));

        Assert.True(RationalFunction.IsEquivalent(a, b));
        Assert.True(RationalFunction.ProbablyEqual(a, b, seed: 1));
        Assert.False(RationalFunction.IsEquivalent(a, 1 / (S + 2)));
        Assert.False(RationalFunction.ProbablyEqual(a, 1 / (S + 2), seed: 1));
    }

    [Fact]
    public void ProbablyEqual_SkipsPolesOfTheDenominators()
    {
        // At a pole both cross products are 0, so 1/s and 2/s would look equal there. Find a seed whose first point
        // is s = 0 (the first value drawn is the numerator of s) and check that this point is skipped.
        int seed = Enumerable.Range(0, 1_000_000).First(candidate => new Random(candidate).Next(-1000, 1001) == 0);

        Assert.False(RationalFunction.ProbablyEqual(1 / S, 2 / S, seed, points: 1));
        Assert.True(RationalFunction.ProbablyEqual(1 / S, 2 / (2 * S), seed, points: 1));
    }

    [Fact]
    public void ProbablyEqual_UsesEveryPoint()
    {
        // b = a + (s - v) where v is the first random point of the seed: they agree there and differ elsewhere.
        const int Seed = 1;
        var random = new Random(Seed);
        BigRational first = new(random.Next(-1000, 1001), random.Next(1, 1001));
        RationalFunction a = 1 / (S + 1);
        RationalFunction b = a + S - first;

        Assert.True(RationalFunction.ProbablyEqual(a, b, Seed, points: 1));
        Assert.False(RationalFunction.ProbablyEqual(a, b, Seed, points: 3));
    }

    [Fact]
    public void ProbablyEqual_InvalidPoints_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RationalFunction.ProbablyEqual(S, S, seed: 1, points: 0));
    }

    // Properties

    [Fact]
    public void ProbablyEqual_AgreesWithIsEquivalent()
    {
        Property.ForAll(20261238, 300, r => (Pair: RandomPair(r), Seed: r.Next()), c => Size(c.Pair.A) + Size(c.Pair.B), c =>
        {
            bool exact = RationalFunction.IsEquivalent(c.Pair.A, c.Pair.B);

            Assert.Equal(exact, RationalFunction.ProbablyEqual(c.Pair.A, c.Pair.B, c.Seed));
            Assert.Equal(exact, c.Pair.A == c.Pair.B);
        });
    }

    [Fact]
    public void Substitute_ThenEvaluate_EqualsEvaluateAtSubstitutedValue()
    {
        Property.ForAll(20261239, 200, r => (F: RandomFunction(r), V: RandomFunction(r), S: r.Next(-9, 10), G: r.Next(-9, 10), H: r.Next(1, 10)), c => Size(c.F) + Size(c.V), c =>
        {
            // Second method: evaluate the value first, then the function at that number.
            var point = new Dictionary<Symbol, BigRational> { [SymS] = c.S, [SymG1] = c.G, [SymH1] = R(1, c.H) };
            if (c.V.Denominator.Evaluate(point).IsZero)
            {
                return;
            }

            BigRational g1 = c.V.Evaluate(point);
            var inner = new Dictionary<Symbol, BigRational>(point) { [SymG1] = g1 };
            if (c.F.Denominator.Evaluate(inner).IsZero)
            {
                return;
            }

            RationalFunction substituted = c.F.Substitute(SymG1, c.V);
            Assert.Equal(c.F.Evaluate(inner), substituted.Evaluate(point));
        });
    }

    // Generators

    private static readonly Symbol[] Pool = [SymG1, SymH1, SymS];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 4)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], 1))),
             new BigRational(random.Next(-4, 5), random.Next(1, 3)))));

    private static Polynomial RandomNonZeroPolynomial(Random random)
    {
        Polynomial p = RandomPolynomial(random);
        return p.IsZero ? Polynomial.Of(Pool[random.Next(Pool.Length)]) + 1 : p;
    }

    private static RationalFunction RandomFunction(Random random) => new(RandomPolynomial(random), RandomNonZeroPolynomial(random));

    // Half of the pairs are equal functions written differently, the other half differ by a small random function.
    private static (RationalFunction A, RationalFunction B) RandomPair(Random random)
    {
        RationalFunction a = RandomFunction(random);
        Polynomial factor = RandomNonZeroPolynomial(random);
        RationalFunction b = random.Next(2) == 0
            ? new RationalFunction(a.Numerator * factor, a.Denominator * factor)
            : a + (new RationalFunction(RandomPolynomial(random), RandomNonZeroPolynomial(random)) * R(1, 1000));
        return (a, b);
    }

    private static int Size(RationalFunction f) => f.Numerator.Terms.Count + f.Denominator.Terms.Count;
}
