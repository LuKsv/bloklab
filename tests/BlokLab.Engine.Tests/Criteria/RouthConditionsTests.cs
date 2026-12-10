using BlokLab.Engine.Criteria;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthConditionsTests
{
    private static ParameterConditions Solve(string polynomial) => RouthConditions.Solve(CharacteristicPolynomial.Parse(polynomial).Polynomial!)!;

    [Theory]
    [InlineData("s^3 + 3s^2 + 2s + K", "0 < K < 6")]
    [InlineData("s^3 + 2s^2 + K*s + 1", "K > 1/2")]
    [InlineData("s^2 + K*s + 4", "K > 0")]
    [InlineData("s^4 + 2s^3 + 3s^2 + 2s + K", "0 < K < 2")]
    [InlineData("K*s^3 + s^2 + s + 1", "0 < K < 1")]
    [InlineData("s^2 + 3s + K", "K > 0")]
    [InlineData("s^3 + 10s^2 + 31s + 30 + K", "-30 < K < 280")]
    public void Textbook_ExactConditions(string polynomial, string expected)
    {
        ParameterConditions conditions = Solve(polynomial);

        Assert.True(conditions.IsExact);
        Assert.Equal(expected, conditions.Text());
    }

    [Fact]
    public void ASquaredParameter_GivesTwoIntervalsWithApproximateEnds()
    {
        // s^3 + 3s^2 + 2s + K^2: 0 < K^2 < 6.
        ParameterConditions conditions = Solve("s^3 + 3s^2 + 2s + K^2");

        Assert.False(conditions.IsExact);
        Assert.Equal(2, conditions.Intervals.Length);
        Assert.Equal("≈-2,449 < K < 0 lub 0 < K < ≈2,449", conditions.Text());
        Assert.True(conditions.Contains(1));
        Assert.True(conditions.Contains(-2));
        Assert.False(conditions.Contains(3));
        Assert.False(conditions.Contains(0));
    }

    [Fact]
    public void WhenNoValueHelps_TheSetIsEmpty()
    {
        // The element of s^2 is identically zero for every K.
        ParameterConditions conditions = Solve("s^4 + s^3 + s^2 + s + K");

        Assert.True(conditions.IsEmpty);
        Assert.Equal("brak takich K", conditions.Text());
    }

    [Fact]
    public void EveryValueMayWork_WhenTheParameterDoesNotMatter()
    {
        ParameterConditions conditions = Solve("s^2 + 3s + 2 + 0*K + K^2 + 1");

        Assert.False(conditions.IsEmpty);
    }

    [Theory]
    [InlineData("s^3 + 3s^2 + 2s + 1")]
    [InlineData("s^3 + K*s^2 + L*s + 1")]
    public void NeedsExactlyOneParameter(string polynomial) =>
        Assert.Null(RouthConditions.Solve(CharacteristicPolynomial.Parse(polynomial).Polynomial!));

    // The independent check: the numerical roots at points inside and outside the intervals.
    [Fact]
    public void TheSetAgreesWithTheRootsOfThePolynomialAtSamplePoints()
    {
        const string Template = "s^4 + 6s^3 + 11s^2 + 6s + K";
        ParameterConditions conditions = Solve(Template);

        for (double k = -2; k <= 12; k += 0.5)
        {
            string text = Template.Replace("K", $"({k.ToString(System.Globalization.CultureInfo.InvariantCulture)})", StringComparison.Ordinal);
            RouthVerdict verdict = RouthCriterion.Judge(CharacteristicPolynomial.Parse(text).Polynomial!)!;
            bool stable = verdict.Stability == RouthStability.AsymptoticallyStable;
            Assert.True(stable == conditions.Contains(k), $"K = {k}: roots say {stable}, conditions say {conditions.Contains(k)} ({conditions.Text()})");
        }
    }
}
