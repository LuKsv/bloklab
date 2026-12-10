using BlokLab.Algebra;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

public class HurwitzTests
{
    private static CharacteristicPolynomial P(string text) => CharacteristicPolynomial.Parse(text).Polynomial!;

    [Fact]
    public void TheMatrix_OfAQuartic_HasTheClassicShape()
    {
        // a0..a4 = 1 2 3 4 5: rows (a1 a3 0 0), (a0 a2 a4 0), (0 a1 a3 0), (0 a0 a2 a4).
        ImmutableArrayOfRows matrix = new(HurwitzCriterion.Matrix(P("s^4 + 2s^3 + 3s^2 + 4s + 5")));

        Assert.Equal(["2 4 0 0", "1 3 5 0", "0 2 4 0", "0 1 3 5"], matrix.Rows);
    }

    private sealed class ImmutableArrayOfRows(System.Collections.Immutable.ImmutableArray<System.Collections.Immutable.ImmutableArray<Polynomial>> matrix)
    {
        public string[] Rows => [.. matrix.Select(row => string.Join(' ', row.Select(entry => entry.IsZero ? "0" : entry.Terms[0].Coefficient.ToString())))];
    }

    [Fact]
    public void TheMinors_OfACubic_AreTheKnownDeterminants()
    {
        // s^3 + 3s^2 + 2s + K: Δ1 = 3, Δ2 = 3·2 − 1·K = 6 − K, Δ3 = K(6 − K).
        var minors = HurwitzCriterion.Minors(P("s^3 + 3s^2 + 2s + K"));

        Assert.Equal(BlockValues.Parse("3").Numerator, minors[0]);
        Assert.Equal(BlockValues.Parse("6 - K").Numerator, minors[1]);
        Assert.Equal(BlockValues.Parse("K*(6 - K)").Numerator, minors[2]);
    }

    [Theory]
    [InlineData("s^3 + 3s^2 + 2s + 1", true)]
    [InlineData("s^3 + 3s^2 + 2s + 7", false)]
    [InlineData("s^2 + 3s + 2", true)]
    [InlineData("-s^2 - 3s - 2", true)]
    [InlineData("s^2 + 1", false)]
    [InlineData("s^3 + s^2 + 2s + 8", false)]
    public void NumericVerdicts(string polynomial, bool stable) => Assert.Equal(stable, HurwitzCriterion.IsStable(P(polynomial)));

    [Fact]
    public void AParameter_HasNoNumericVerdict_ButHasConditions()
    {
        CharacteristicPolynomial polynomial = P("s^3 + 3s^2 + 2s + K");

        Assert.Null(HurwitzCriterion.IsStable(polynomial));
        Assert.Equal("0 < K < 6", HurwitzCriterion.Conditions(polynomial)!.Text());
    }

    [Fact]
    public void Twenty_Cases_AgreeWithRouth()
    {
        var random = new Random(777);
        int compared = 0;
        while (compared < 20)
        {
            int degree = random.Next(2, 7);
            string text = string.Join(" + ", Enumerable.Range(0, degree + 1).Select(i => $"({(i == 0 ? random.Next(1, 4) : random.Next(-3, 9))})*s^{degree - i}"));
            CharacteristicPolynomial polynomial = P(text);
            if (polynomial.Degree != degree)
            {
                continue;
            }

            RouthVerdict routh = RouthCriterion.Judge(polynomial)!;
            bool stable = routh.Stability == RouthStability.AsymptoticallyStable;
            Assert.True(stable == HurwitzCriterion.IsStable(polynomial), $"{text}: Routh {routh.Stability}, Hurwitz {HurwitzCriterion.IsStable(polynomial)}");
            compared++;
        }
    }

    [Theory]
    [InlineData("s^3 + 3s^2 + 2s + K")]
    [InlineData("s^4 + 2s^3 + 3s^2 + 2s + K")]
    [InlineData("K*s^3 + s^2 + s + 1")]
    [InlineData("s^3 + 2s^2 + K*s + 1")]
    [InlineData("s^3 + 10s^2 + 31s + 30 + K")]
    public void TheConditions_AgreeWithRouthConditions(string text)
    {
        CharacteristicPolynomial polynomial = P(text);

        Assert.Equal(RouthConditions.Solve(polynomial)!.Text(), HurwitzCriterion.Conditions(polynomial)!.Text());
    }

    [Fact]
    public void TheExplanation_HasAStepForEveryMinor()
    {
        Solution solution = HurwitzCriterion.Explain(P("s^3 + 3s^2 + 2s + 1"));

        // polynomial, matrix, three minors, conclusion
        Assert.Equal(6, solution.Steps.Length);
        Assert.Contains("stabilny", string.Concat(solution.Steps[^1].Body.Segments.OfType<RichText.TextSegment>().Select(t => t.Text)));
        Assert.Equal(6, HurwitzCriterion.Explain(P("s^3 + 3s^2 + 2s + K")).Steps.Length);
    }
}
