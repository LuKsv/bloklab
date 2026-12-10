using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Algebra.Tests.Numeric;

public class PartialFractionsTests
{
    private static UnivariatePolynomial P(params BigRational[] coefficients) => UnivariatePolynomial.FromCoefficients(coefficients);

    private static RationalFunction F(UnivariatePolynomial numerator, UnivariatePolynomial denominator) =>
        new(numerator.ToPolynomial(Symbol.S), denominator.ToPolynomial(Symbol.S));

    private static PartialFractionTerm T(UnivariatePolynomial numerator, UnivariatePolynomial @base, int power = 1) => new(numerator, @base, power);

    private static readonly BigRational Quarter = new(1, 4);

    // Cases solved by hand (residues, comparing coefficients), independent of the code under test.
    public static TheoryData<int> Cases() => [.. Enumerable.Range(0, 10)];

    private static (RationalFunction Function, UnivariatePolynomial Whole, PartialFractionTerm[] Terms) Case(int index) => index switch
    {
        // 1/(s(s+1)) = 1/s − 1/(s+1)
        0 => (F(P(1), P(1, 1, 0)), P(), [T(P(1), P(1, 0)), T(P(-1), P(1, 1))]),
        // 1/((s+1)(s+2)) = 1/(s+1) − 1/(s+2)
        1 => (F(P(1), P(1, 3, 2)), P(), [T(P(1), P(1, 1)), T(P(-1), P(1, 2))]),
        // (s+3)/((s+1)(s+2)) = 2/(s+1) − 1/(s+2)
        2 => (F(P(1, 3), P(1, 3, 2)), P(), [T(P(2), P(1, 1)), T(P(-1), P(1, 2))]),
        // 1/(s+1)²
        3 => (F(P(1), P(1, 2, 1)), P(), [T(P(1), P(1, 1), 2)]),
        // 1/(s²(s+1)) = −1/s + 1/s² + 1/(s+1)
        4 => (F(P(1), P(1, 1, 0, 0)), P(), [T(P(-1), P(1, 0)), T(P(1), P(1, 0), 2), T(P(1), P(1, 1))]),
        // 1/(s(s²+1)) = 1/s − s/(s²+1)
        5 => (F(P(1), P(1, 0, 1, 0)), P(), [T(P(1), P(1, 0)), T(P(-1, 0), P(1, 0, 1))]),
        // (s²+1)/(s(s+1)) = 1 + 1/s − 2/(s+1)
        6 => (F(P(1, 0, 1), P(1, 1, 0)), P(1), [T(P(1), P(1, 0)), T(P(-2), P(1, 1))]),
        // 1/((s+1)(s²+2s+5)) = (1/4)/(s+1) − (s+1)/4/(s²+2s+5)
        7 => (F(P(1), P(1, 3, 7, 5)), P(), [T(P(Quarter), P(1, 1)), T(P(-Quarter, -Quarter), P(1, 2, 5))]),
        // 2/(s(s+1)(s+2)) = 1/s − 2/(s+1) + 1/(s+2)
        8 => (F(P(2), P(1, 3, 2, 0)), P(), [T(P(1), P(1, 0)), T(P(-2), P(1, 1)), T(P(1), P(1, 2))]),
        // 1/(s²(s+1)²) = −2/s + 1/s² + 2/(s+1) + 1/(s+1)²
        9 => (F(P(1), P(1, 2, 1, 0, 0)), P(), [T(P(-2), P(1, 0)), T(P(1), P(1, 0), 2), T(P(2), P(1, 1)), T(P(1), P(1, 1), 2)]),
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Decomposition_MatchesTheHandSolvedResult_AndAddsUpToTheFunction(int index)
    {
        (RationalFunction function, UnivariatePolynomial whole, PartialFractionTerm[] terms) = Case(index);

        PartialFractions result = PartialFractions.Of(function, Symbol.S);

        Assert.Equal(whole, result.WholePart);
        Assert.Equal(terms, result.Terms.ToArray());
        Assert.Equal(function, result.ToRationalFunction());
    }

    [Fact]
    public void APolynomial_HasOnlyTheWholePart()
    {
        PartialFractions result = PartialFractions.Of(RationalFunction.FromPolynomial(P(1, 0, 1).ToPolynomial(Symbol.S)), Symbol.S);

        Assert.Equal(P(1, 0, 1), result.WholePart);
        Assert.Empty(result.Terms);
    }

    [Fact]
    public void ManyRandomDenominators_AddUpToTheOriginal()
    {
        var random = new Random(20260101);
        for (int run = 0; run < 40; run++)
        {
            UnivariatePolynomial denominator = P(1);
            int factors = random.Next(1, 4);
            for (int i = 0; i < factors; i++)
            {
                denominator *= random.Next(3) == 0
                    ? P(1, random.Next(0, 4), random.Next(4, 9)).Pow(random.Next(1, 3))
                    : P(random.Next(1, 3), random.Next(-3, 4)).Pow(random.Next(1, 3));
            }

            UnivariatePolynomial numerator = P(Enumerable.Range(0, random.Next(1, denominator.Degree + 3)).Select(_ => new BigRational(random.Next(-5, 6))).ToArray());
            if (numerator.IsZero)
            {
                continue;
            }

            RationalFunction function = F(numerator, denominator);
            PartialFractions result = PartialFractions.Of(function, Symbol.S);

            Assert.True(function == result.ToRationalFunction(), $"run {run}: {function}");
        }
    }

    [Fact]
    public void Display_ReadsLikeOnTheBlackboard()
    {
        (RationalFunction function, _, _) = Case(6);

        string shown = UnicodeFormatter.Format(PartialFractions.Of(function, Symbol.S).ToMathNode());

        Assert.Contains("1", shown);
        Assert.Contains("−", shown);
        Assert.Contains("s + 1", shown);
    }

    [Fact]
    public void AnotherSymbol_IsRejected()
    {
        Polynomial withK = Polynomial.Of(Symbol.S) + Polynomial.Of(new Symbol("K"));

        Assert.Throws<ArgumentException>(() => PartialFractions.Of(new RationalFunction(Polynomial.One, withK), Symbol.S));
    }
}
