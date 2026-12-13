using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Frequency;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Frequency;

public class StabilityMarginsTests
{
    private static RationalFunction G(string text) => BlockValues.Parse(text);

    // The stability of the unity-feedback loop, found independently by the Routh criterion on N + D.
    private static RouthStability ClosedLoop(RationalFunction openLoop) =>
        RouthCriterion.Judge(CharacteristicPolynomial.FromPolynomial(openLoop.Numerator + openLoop.Denominator).Polynomial!)!.Stability;

    private static double Degrees(double radians) => radians * 180 / Math.PI;

    // 1/(s(s+1)(s+2)): the phase is -90° - atan ω - atan(ω/2), which is -180° when ω·ω/2 = 1, so ωπ = √2;
    // there |G| = 1/(ω·√(1+ω²)·√(4+ω²)) = 1/(√2·√3·√6) = 1/6, so the gain margin is 6 = 15,563 dB.
    // The gain crossover solves ω²(1+ω²)(4+ω²) = 1, i.e. x³ + 5x² + 4x - 1 = 0 for x = ω².
    [Fact]
    public void ThreeLags_WithAnIntegrator_HasTheHandComputedMargins()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1/(s*(s+1)*(s+2))"));

        PhaseCrossover phase = Assert.Single(margins.PhaseCrossovers);
        Assert.Equal(Math.Sqrt(2), phase.Frequency, 6);
        Assert.Equal(6, phase.GainMargin, 6);
        Assert.Equal(15.5630, margins.GainMarginDb!.Value, 3);

        GainCrossover gain = Assert.Single(margins.GainCrossovers);
        double x = gain.Frequency * gain.Frequency;
        Assert.Equal(0, (x * x * x) + (5 * x * x) + (4 * x) - 1, 9);
        Assert.Equal(0.4458, gain.Frequency, 3);
        Assert.Equal(90 - Degrees(Math.Atan(gain.Frequency)) - Degrees(Math.Atan(gain.Frequency / 2)), gain.PhaseMarginDegrees, 6);
        Assert.Equal(53.4, margins.PhaseMarginDegrees!.Value, 1);
        Assert.True(margins.AllMarginsPositive);
        Assert.Equal(RouthStability.AsymptoticallyStable, ClosedLoop(G("1/(s*(s+1)*(s+2))")));
    }

    // 1/(s(s+1)): |G| = 1 when ω⁴ + ω² - 1 = 0, ω² = (√5 - 1)/2; the phase -90° - atan ω never reaches -180°.
    [Fact]
    public void SecondOrderWithAnIntegrator_HasAPhaseMarginAndNoGainMargin()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1/(s*(s+1))"));

        double omega = Math.Sqrt((Math.Sqrt(5) - 1) / 2);
        Assert.Equal(omega, margins.GainCrossoverFrequency!.Value, 6);
        Assert.Equal(90 - Degrees(Math.Atan(omega)), margins.PhaseMarginDegrees!.Value, 6);
        Assert.Equal(51.827, margins.PhaseMarginDegrees.Value, 3);
        Assert.Empty(margins.PhaseCrossovers);
        Assert.Null(margins.GainMarginDb);
        Assert.Null(margins.PhaseCrossoverFrequency);
    }

    // 1/(s+1)³: the phase is -3·atan ω = -180° at ω = √3, where |G| = 1/(1+3)^(3/2) = 1/8 (18,062 dB); |G| < 1 for ω > 0.
    [Fact]
    public void ThreeEqualLags_HaveAGainMarginButNoGainCrossover()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1/(s+1)^3"));

        Assert.Equal(Math.Sqrt(3), margins.PhaseCrossoverFrequency!.Value, 6);
        Assert.Equal(8, margins.PhaseCrossovers[0].GainMargin, 6);
        Assert.Equal(18.0618, margins.GainMarginDb!.Value, 3);
        Assert.Empty(margins.GainCrossovers);
        Assert.Null(margins.PhaseMarginDegrees);
    }

    // Ten times the gain of the first example: the gain margin is 6/10 = 0,6 = -4,437 dB; N + D = s³ + 3s² + 2s + 10 is unstable.
    [Fact]
    public void TooMuchGain_GivesNegativeMargins_AndAnUnstableClosedLoop()
    {
        RationalFunction loop = G("10/(s*(s+1)*(s+2))");
        StabilityMargins margins = StabilityMargins.Of(loop);

        Assert.Equal(0.6, margins.PhaseCrossovers[0].GainMargin, 6);
        Assert.Equal(-4.4370, margins.GainMarginDb!.Value, 3);
        Assert.True(margins.PhaseMarginDegrees < 0);
        Assert.False(margins.AllMarginsPositive);
        Assert.Equal(RouthStability.Unstable, ClosedLoop(loop));
    }

    // 6/(s(s+1)(s+2)): s³ + 3s² + 2s + 6 has the pair ±j√2, so the loop is on the stability limit and the gain margin is 1 (0 dB).
    [Fact]
    public void TheCriticalGain_HasAZeroGainMargin_AndAMarginalClosedLoop()
    {
        RationalFunction loop = G("6/(s*(s+1)*(s+2))");

        Assert.Equal(0, StabilityMargins.Of(loop).GainMarginDb!.Value, 6);
        Assert.Equal(RouthStability.Marginal, ClosedLoop(loop));
    }

    // 1000/(s+1): ωc = √(1000² - 1) ≈ 999,9995, far above the pole; the phase there is -atan ωc, so the margin is 180° - 89,9427° = 90,0573°.
    [Fact]
    public void ACrossoverFarAboveThePoles_IsFound()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1000/(s+1)"));

        Assert.Equal(Math.Sqrt((1000.0 * 1000) - 1), margins.GainCrossoverFrequency!.Value, 3);
        Assert.Equal(90.0573, margins.PhaseMarginDegrees!.Value, 3);
        Assert.Empty(margins.PhaseCrossovers);
    }

    [Fact]
    public void AMagnitudeBelowOneEverywhere_HasNoCrossovers()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1/(1000*s+10)"));

        Assert.Empty(margins.GainCrossovers);
        Assert.Empty(margins.PhaseCrossovers);
        Assert.True(margins.AllMarginsPositive);
    }

    // 1/s²: the phase is -180° at every frequency, |G| = 1 at ω = 1, so the phase margin is 0°.
    [Fact]
    public void ADoubleIntegrator_HasAZeroPhaseMargin()
    {
        StabilityMargins margins = StabilityMargins.Of(G("1/s^2"));

        Assert.Equal(1, margins.GainCrossoverFrequency!.Value, 6);
        Assert.Equal(0, margins.PhaseMarginDegrees!.Value, 6);
        Assert.False(margins.AllMarginsPositive);
    }

    [Theory]
    [InlineData("1/(s*(s+1)*(s+2))", 0.7)]
    [InlineData("5/((s+1)*(s+3)*(s+5))", 2.0)]
    public void PhaseDegreesAt_IsContinuousAndAgreesWithTheArgumentOfGjw(string transfer, double omega)
    {
        double phase = FrequencyResponse.PhaseDegreesAt(G(transfer), omega);
        double principal = Degrees(Complex.Log(FrequencyResponse.At(G(transfer), omega)).Imaginary);

        double difference = (phase - principal) % 360;
        Assert.True(Math.Abs(difference) < 1e-6 || Math.Abs(Math.Abs(difference) - 360) < 1e-6);
    }

    [Fact]
    public void AParameter_AndZero_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => StabilityMargins.Of(G("K/(s+1)")));
        Assert.Throws<ArgumentException>(() => StabilityMargins.Of(RationalFunction.Zero));
        Assert.Throws<ArgumentException>(() => FrequencyResponse.PhaseDegreesAt(G("1/(s+1)"), 0));
    }
}
