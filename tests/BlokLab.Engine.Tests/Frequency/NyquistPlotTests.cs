using BlokLab.Algebra;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Frequency;

namespace BlokLab.Engine.Tests.Frequency;

public class NyquistPlotTests
{
    private static RationalFunction G(string text) => BlockValues.Parse(text);

    // The number of closed-loop poles in the right half-plane found independently: the Routh table of N + D.
    private static int RoutheRightPoles(RationalFunction openLoop) =>
        RouthCriterion.Judge(CharacteristicPolynomial.FromPolynomial(openLoop.Numerator + openLoop.Denominator).Polynomial!)!.RightHalfPlaneRoots;

    // By hand: (s+1)³ + K = s³ + 3s² + 3s + (1 + K) is stable for K < 8 (Hurwitz 9 > 1 + K), with two poles in the right half-plane above.
    [Theory]
    [InlineData("5/(s+1)^3", 0, 0)]
    [InlineData("10/(s+1)^3", 2, 0)]
    [InlineData("1/(s*(s+1))", 0, 0)]                // s² + s + 1, an integrator is bypassed
    [InlineData("1/(s*(s+1)*(s+2))", 0, 0)]          // s³ + 3s² + 2s + 1
    [InlineData("10/(s*(s+1)*(s+2))", 2, 0)]         // s³ + 3s² + 2s + 10: Hurwitz 6 < 10
    [InlineData("(s+1)/s^2", 0, 0)]                  // s² + s + 1, a double integrator
    [InlineData("10/((s^2+1)*(s+1))", 2, 0)]         // s³ + s² + s + 11: poles ±j on the axis
    [InlineData("2/(s-1)", -1, 1)]                   // s + 1: stable although G has a pole at 1 (one counterclockwise turn)
    [InlineData("0.5/(s-1)", 0, 1)]                  // s - 0,5: one closed-loop pole at 0,5
    public void TheCriterion_GivesTheHandCountsOfEncirclementsAndPoles(string openLoop, int clockwise, int openPoles)
    {
        NyquistPlot plot = NyquistPlot.Of(G(openLoop));

        Assert.Null(plot.Message);
        Assert.Equal(clockwise, plot.ClockwiseEncirclements);
        Assert.Equal(openPoles, plot.OpenLoopRightPoles);
        Assert.Equal(clockwise + openPoles, plot.ClosedLoopRightPoles);
        Assert.Equal(RoutheRightPoles(G(openLoop)), plot.ClosedLoopRightPoles);
        Assert.Equal(plot.ClosedLoopRightPoles == 0, plot.IsStable);
    }

    [Fact]
    public void TheCurve_StartsAtTheStaticGain_AndEndsAtZero()
    {
        NyquistPlot plot = NyquistPlot.Of(G("5/(s+1)^3"));

        Assert.Equal(5, plot.Curve[0].Real, 3);
        Assert.InRange(plot.Curve[0].Imaginary, -0.05, 0);
        Assert.True(plot.Curve[^1].Magnitude < 1e-3);
        Assert.Equal(plot.Frequencies.Length, plot.Curve.Length);
        Assert.True(plot.Frequencies.Zip(plot.Frequencies.Skip(1)).All(pair => pair.Second > pair.First));
    }

    [Fact]
    public void TheCriticalGain_PassesThroughMinusOne()
    {
        // K = 8: (s + 1)³ + 8 has the pair ±j√3, and G(j√3) = 8/(1 + j√3)³ = -1.
        Assert.True(NyquistPlot.Of(G("8/(s+1)^3")).PassesThroughMinusOne);
        Assert.False(NyquistPlot.Of(G("5/(s+1)^3")).PassesThroughMinusOne);
        Assert.False(NyquistPlot.Of(G("8/(s+1)^3")).IsStable);
    }

    [Fact]
    public void AnImproperTransfer_IsAPolishMessage()
    {
        NyquistPlot plot = NyquistPlot.Of(G("s^2/(s+1)"));

        Assert.Contains("niewłaściwa", plot.Message, StringComparison.Ordinal);
        Assert.Empty(plot.Curve);
        Assert.False(plot.IsStable);
    }

    [Fact]
    public void AParameter_AndZero_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => NyquistPlot.Of(G("K/(s+1)")));
        Assert.Throws<ArgumentException>(() => NyquistPlot.Of(RationalFunction.Zero));
    }
}
