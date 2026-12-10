using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class StabilityTests
{
    private static Stability Of(string transfer) => Stability.Of(PolesAndZeros.Of(BlockValues.Parse(transfer)));

    [Fact]
    public void AllPolesInTheLeftHalfPlane_IsStable_AndListsThePoles()
    {
        Stability result = Of("4/(s^2 + 2*s + 4)");

        Assert.Equal(StabilityVerdict.Stable, result.Verdict);
        Assert.Contains("−1 ± 1,7321j", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("Re < 0", result.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void PoleOnTheImaginaryAxis_IsMarginal_AndNamesIt()
    {
        Stability pair = Of("1/(s*(s+1))");
        Stability oscillator = Of("1/(s^2 + 4)");

        Assert.Equal(StabilityVerdict.Marginal, pair.Verdict);
        Assert.Contains("biegun 0 leży na osi urojonej", pair.Explanation, StringComparison.Ordinal);
        Assert.Equal(StabilityVerdict.Marginal, oscillator.Verdict);
        Assert.Contains("± 2j", oscillator.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void PoleInTheRightHalfPlane_IsUnstable_AndNamesOnlyThatPole()
    {
        Stability result = Of("1/((s-2)*(s+1))");

        Assert.Equal(StabilityVerdict.Unstable, result.Verdict);
        Assert.Single(result.DecidingPoles);
        Assert.Contains("biegun 2 leży w prawej półpłaszczyźnie", result.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void ComplexPairWithPositiveRealPart_IsUnstable()
    {
        Assert.Equal(StabilityVerdict.Unstable, Of("1/(s^2 - 2*s + 5)").Verdict);
    }

    [Fact]
    public void TransferWithoutPoles_IsStable()
    {
        Stability result = Of("5");

        Assert.Equal(StabilityVerdict.Stable, result.Verdict);
        Assert.Contains("nie ma biegunów", result.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void UnstablePoleAndAnAxisPole_IsUnstable()
    {
        Assert.Equal(StabilityVerdict.Unstable, Of("1/(s*(s-1))").Verdict);
    }
}
