using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class FrequencyResponseTests
{
    private static RationalFunction G(string text) => BlockValues.Parse(text);

    private static FrequencyResponse Single(string transfer, double omega) => FrequencyResponse.Of(G(transfer), omega, omega * 10, 2);

    // Elementary terms at one frequency, worked by hand: (transfer, ω, magnitude in dB, phase in degrees).
    [Theory]
    [InlineData("10", 1, 20.0, 0.0)]                          // gain 10: 20 dB, no phase
    [InlineData("-2", 1, 6.0206, 180.0)]                      // negative gain: 20 log 2 and 180°
    [InlineData("1/s", 1, 0.0, -90.0)]                        // integrator: -20 log ω, -90°
    [InlineData("1/s", 10, -20.0, -90.0)]
    [InlineData("s", 10, 20.0, 90.0)]                         // differentiator: +20 log ω, +90°
    [InlineData("1/s^2", 10, -40.0, -180.0)]                  // double integrator
    [InlineData("1/(s+1)", 1, -3.0103, -45.0)]                // lag: -10 log 2 and -45° at the corner
    [InlineData("1/(s+1)", 10, -20.0432, -84.2894)]           // -10 log 101, -atan 10
    [InlineData("s+1", 1, 3.0103, 45.0)]                      // lead: +10 log 2 and +45°
    [InlineData("1/(s^2+s+1)", 1, 0.0, -90.0)]                // D(j) = j, so |G| = 1
    [InlineData("1/(s*(s+1))", 1, -3.0103, -135.0)]           // 1/(1·√2) and -90° - 45°
    [InlineData("1/(s+1)^2", 1, -6.0206, -90.0)]              // twice the lag
    public void ElementaryTerms_MatchTheHandValues(string transfer, double omega, double db, double degrees)
    {
        FrequencyResponse response = Single(transfer, omega);

        Assert.Null(response.Message);
        Assert.Equal(omega, response.Frequencies[0], 9);
        Assert.Equal(db, response.MagnitudeDb[0], 3);
        Assert.Equal(degrees, response.PhaseDegrees[0], 3);
    }

    [Theory]
    [InlineData("1/(s*(s+1)*(s+10))", 0.37)]
    [InlineData("(s+1)/(s^2+2*s+5)", 2.0)]
    [InlineData("10*(s+2)/(s*(s+5)*(s^2+s+4))", 1.3)]
    public void TheMagnitude_AgreesWithTheDirectValueOfGjw(string transfer, double omega)
    {
        FrequencyResponse response = Single(transfer, omega);

        Assert.Equal(20 * Math.Log10(FrequencyResponse.At(G(transfer), omega).Magnitude), response.MagnitudeDb[0], 9);
        Assert.Equal(response.MagnitudeDb[0], FrequencyResponse.MagnitudeDbAt(G(transfer), omega), 9);
    }

    [Theory]
    [InlineData("1/(s*(s+1)*(s+10))")]
    [InlineData("1/(s^2+0.2*s+1)")]
    [InlineData("1/(s^3*(s+1))")]
    [InlineData("(s+1)/(s^2+2*s+5)")]
    [InlineData("-3/(s+2)")]
    public void ThePhase_IsContinuous_AndMatchesTheArgumentOfGjwModulo360(string transfer)
    {
        FrequencyResponse response = FrequencyResponse.Of(G(transfer));

        for (int i = 1; i < response.Frequencies.Length; i++)
        {
            Assert.True(Math.Abs(response.PhaseDegrees[i] - response.PhaseDegrees[i - 1]) < 90, $"jump at {response.Frequencies[i]}");
        }

        for (int i = 0; i < response.Frequencies.Length; i += 17)
        {
            double principal = System.Numerics.Complex.Log(FrequencyResponse.At(G(transfer), response.Frequencies[i])).Imaginary * 180 / Math.PI;
            double difference = (response.PhaseDegrees[i] - principal) % 360;
            Assert.True(Math.Abs(difference) < 1e-6 || Math.Abs(Math.Abs(difference) - 360) < 1e-6, $"phase differs from arg G(jω) at {response.Frequencies[i]}");
        }
    }

    [Fact]
    public void UnderdampedSecondOrder_PhaseFallsAlmostFromZeroToAlmostMinus180()
    {
        FrequencyResponse response = FrequencyResponse.Of(G("1/(s^2+0.2*s+1)"));

        // By hand: phase = -atan2(0,2ω, 1 - ω²); at ω = 0,1 it is -atan(0,02/0,99) = -1,1573°, at ω = 10 it is -(180° - 1,1573°).
        Assert.Equal(-1.1573, response.PhaseDegrees[0], 3);
        Assert.Equal(-178.8427, response.PhaseDegrees[^1], 3);
        Assert.True(response.PhaseDegrees.Zip(response.PhaseDegrees.Skip(1)).All(pair => pair.Second <= pair.First + 1e-9));
    }

    [Fact]
    public void TheGrid_IsLogarithmic_AndCoversThePolesAndZerosWithADecadeOfMargin()
    {
        // The roots are -10 and 0 (ignored: the origin has no frequency of its own): 1 … 100.
        FrequencyResponse response = FrequencyResponse.Of(G("1/(s*(s+10))"));

        Assert.Equal(1, response.Frequencies[0], 9);
        Assert.Equal(100, response.Frequencies[^1], 6);
        double ratio = response.Frequencies[1] / response.Frequencies[0];
        Assert.All(response.Frequencies.Zip(response.Frequencies.Skip(1)), pair => Assert.Equal(ratio, pair.Second / pair.First, 9));
        Assert.Equal((2 * FrequencyResponse.DefaultPointsPerDecade) + 1, response.Frequencies.Length);
    }

    [Theory]
    [InlineData("5", 0.01, 100)]
    [InlineData("1/s", 0.01, 100)]
    [InlineData("1/(s+3)", 0.1, 100)]            // the root 3 lies between decades 0 and 1: from 10^-1 to 10^2
    [InlineData("1/((s+0.2)*(s+50))", 0.01, 1000)]
    public void DefaultRange_IsFromADecadeBelowToADecadeAboveTheRoots(string transfer, double from, double to)
    {
        (double lowest, double highest) = FrequencyResponse.Range(G(transfer));

        Assert.Equal(from, lowest, 9);
        Assert.Equal(to, highest, 6);
    }

    [Fact]
    public void APoleOnTheImaginaryAxis_GivesNoValueExactlyThere()
    {
        FrequencyResponse response = FrequencyResponse.Of(G("1/(s^2+1)"), 1, 10, 10);

        Assert.True(double.IsNaN(response.MagnitudeDb[0]));
        Assert.True(double.IsNaN(response.PhaseDegrees[0]));
        Assert.True(double.IsFinite(response.MagnitudeDb[1]));
    }

    [Fact]
    public void TheZeroTransfer_IsAPolishMessage()
    {
        FrequencyResponse response = FrequencyResponse.Of(RationalFunction.Zero);

        Assert.Contains("równa zero", response.Message, StringComparison.Ordinal);
        Assert.Empty(response.Frequencies);
    }

    [Fact]
    public void AParameter_IsRejected() => Assert.Throws<ArgumentException>(() => FrequencyResponse.Of(G("K/(s+1)")));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 1)]
    [InlineData(-1, 5)]
    public void WrongRange_IsRejected(double from, double to) =>
        Assert.Throws<ArgumentException>(() => FrequencyResponse.Of(G("1/(s+1)"), from, to));

    [Fact]
    public void WrongNumberOfPoints_IsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FrequencyResponse.Of(G("1/(s+1)"), 1, 10, 1));
}
