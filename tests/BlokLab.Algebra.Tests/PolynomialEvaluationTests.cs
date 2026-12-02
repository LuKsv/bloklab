namespace BlokLab.Algebra.Tests;

public class PolynomialEvaluationTests
{
    private const int Cases = 300;

    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol G2 = new("G2");
    private static readonly Symbol H1 = new("H1");
    private static readonly Symbol S = Symbol.S;

    private static readonly Polynomial PG1 = Polynomial.Of(G1);
    private static readonly Polynomial PH1 = Polynomial.Of(H1);
    private static readonly Polynomial PS = Polynomial.Of(S);

    private static Dictionary<Symbol, BigRational> Values(params (Symbol Symbol, BigRational Value)[] values) =>
        values.ToDictionary(v => v.Symbol, v => v.Value);

    // Examples

    [Fact]
    public void Evaluate_AllSymbolsGiven_ReturnsValue()
    {
        Polynomial p = (PG1 * PH1) + 1;

        Assert.Equal((BigRational)7, p.Evaluate(Values((G1, 2), (H1, 3))));
    }

    [Fact]
    public void Evaluate_FractionsAndPowers_IsExact()
    {
        Polynomial p = (PS.Pow(3) * new BigRational(1, 2)) - (2 * PS) + new BigRational(1, 3);

        // (1/2)(-2/3)^3 - 2(-2/3) + 1/3 = -4/27 + 4/3 + 1/3 = 41/27
        Assert.Equal(new BigRational(41, 27), p.Evaluate(Values((S, new BigRational(-2, 3)))));
    }

    [Fact]
    public void Evaluate_Constant_NeedsNoValues()
    {
        Assert.Equal((BigRational)5, Polynomial.Constant(5).Evaluate(Values()));
        Assert.Equal(BigRational.Zero, Polynomial.Zero.Evaluate(Values()));
    }

    [Fact]
    public void Evaluate_ExtraValues_AreIgnored()
    {
        Assert.Equal((BigRational)4, (PG1 + 1).Evaluate(Values((G1, 3), (H1, 100))));
    }

    [Fact]
    public void Evaluate_MissingSymbol_ThrowsWithSymbolName()
    {
        Polynomial p = (PG1 * PH1) + 1;

        var exception = Assert.Throws<KeyNotFoundException>(() => p.Evaluate(Values((G1, 2))));

        Assert.Contains("H1", exception.Message);
    }

    [Fact]
    public void PartialEvaluate_SomeSymbols_KeepsTheOthers()
    {
        Polynomial p = (PG1 * PH1) + (3 * PG1) + PH1.Pow(2);

        Polynomial partial = p.PartialEvaluate(Values((G1, 2)));

        Assert.Equal((2 * PH1) + 6 + PH1.Pow(2), partial);
    }

    [Fact]
    public void PartialEvaluate_NoValues_ReturnsEqualPolynomial()
    {
        Polynomial p = (PG1 * PH1) + 1;

        Assert.Equal(p, p.PartialEvaluate(Values()));
    }

    [Fact]
    public void PartialEvaluate_CancellingTerms_AreDropped()
    {
        // G1*H1 - 2*H1 with G1 = 2 gives 0.
        Polynomial p = (PG1 * PH1) - (2 * PH1);

        Assert.Equal(Polynomial.Zero, p.PartialEvaluate(Values((G1, 2))));
    }

    [Fact]
    public void Substitute_SquareOfShiftedVariable()
    {
        Polynomial result = PS.Pow(2).Substitute(S, PS + 1);

        Assert.Equal(PS.Pow(2) + (2 * PS) + 1, result);
    }

    [Fact]
    public void Substitute_SymbolInSeveralTerms_UsesItsPowers()
    {
        // G1^2*H1 + G1 + 5 with G1 -> (H1 + 1)
        Polynomial p = (PG1.Pow(2) * PH1) + PG1 + 5;

        Polynomial result = p.Substitute(G1, PH1 + 1);

        Assert.Equal(((PH1 + 1).Pow(2) * PH1) + PH1 + 6, result);
    }

    [Fact]
    public void Substitute_AbsentSymbol_ReturnsEqualPolynomial()
    {
        Polynomial p = PG1 + 1;

        Assert.Equal(p, p.Substitute(H1, PS));
    }

    [Fact]
    public void Substitute_ByConstantOrZero()
    {
        Polynomial p = (PG1 * PH1) + PG1;

        Assert.Equal((3 * PH1) + 3, p.Substitute(G1, Polynomial.Constant(3)));
        Assert.Equal(Polynomial.Zero, p.Substitute(G1, Polynomial.Zero));
    }

    [Fact]
    public void Substitute_ReplacementContainsSameSymbol()
    {
        // s -> s^2 in s + 1 gives s^2 + 1 (each occurrence replaced once).
        Assert.Equal(PS.Pow(2) + 1, (PS + 1).Substitute(S, PS.Pow(2)));
    }

    // Properties

    [Fact]
    public void Evaluate_IsCompatibleWithArithmetic()
    {
        Property.ForAll(20261215, Cases, r => (A: RandomPolynomial(r), B: RandomPolynomial(r), V: RandomValues(r)), c => c.A.Terms.Count + c.B.Terms.Count, c =>
        {
            BigRational a = c.A.Evaluate(c.V);
            BigRational b = c.B.Evaluate(c.V);

            Assert.Equal(a + b, (c.A + c.B).Evaluate(c.V));
            Assert.Equal(a - b, (c.A - c.B).Evaluate(c.V));
            Assert.Equal(a * b, (c.A * c.B).Evaluate(c.V));
            Assert.Equal(a.Pow(3), c.A.Pow(3).Evaluate(c.V));
        });
    }

    [Fact]
    public void Substitute_ThenEvaluate_EqualsEvaluateWithSubstitutedValue()
    {
        Property.ForAll(20261216, Cases, r => (P: RandomPolynomial(r), X: Pool[r.Next(Pool.Length)], Q: RandomPolynomial(r), V: RandomValues(r)), c => c.P.Terms.Count + c.Q.Terms.Count, c =>
        {
            var substitutedValues = new Dictionary<Symbol, BigRational>(c.V) { [c.X] = c.Q.Evaluate(c.V) };

            Assert.Equal(c.P.Evaluate(substitutedValues), c.P.Substitute(c.X, c.Q).Evaluate(c.V));
        });
    }

    [Fact]
    public void PartialEvaluate_ThenEvaluate_EqualsEvaluate()
    {
        Property.ForAll(20261217, Cases, r => (P: RandomPolynomial(r), V: RandomValues(r), Split: r.Next(0, 1 << Pool.Length)), c => c.P.Terms.Count, c =>
        {
            Dictionary<Symbol, BigRational> first = Pool.Where((_, i) => ((c.Split >> i) & 1) == 1).ToDictionary(s => s, s => c.V[s]);

            Polynomial partial = c.P.PartialEvaluate(first);

            Assert.Equal(c.P.Evaluate(c.V), partial.Evaluate(c.V));
            Assert.DoesNotContain(partial.Variables, first.ContainsKey);
            Assert.Equal(c.P.Substitute(Pool[0], Polynomial.Constant(c.V[Pool[0]])).Evaluate(c.V), c.P.Evaluate(c.V));
        });
    }

    // Generators

    private static readonly Symbol[] Pool = [G1, G2, H1, new("K_p"), S];

    private static Polynomial RandomPolynomial(Random random) =>
        Polynomial.FromTerms(Enumerable.Range(0, random.Next(0, 5)).Select(_ =>
            (Monomial.FromFactors(Enumerable.Range(0, random.Next(0, 3)).Select(_ => (Pool[random.Next(Pool.Length)], random.Next(1, 3)))),
             new BigRational(random.Next(-5, 6), random.Next(1, 4)))));

    // A value for every symbol of the pool, in pool order.
    private static Dictionary<Symbol, BigRational> RandomValues(Random random) =>
        Pool.ToDictionary(s => s, _ => new BigRational(random.Next(-6, 7), random.Next(1, 4)));
}
