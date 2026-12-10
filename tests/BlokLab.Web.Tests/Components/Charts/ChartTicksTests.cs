using BlokLab.Web.Components.Charts;

namespace BlokLab.Web.Tests.Components.Charts;

public class ChartTicksTests
{
    [Theory]
    [InlineData(0, 10, new double[] { 0, 2, 4, 6, 8, 10 })]
    [InlineData(0, 1, new double[] { 0, 0.2, 0.4, 0.6, 0.8, 1 })]
    [InlineData(0, 1.2, new double[] { 0, 0.5, 1, 1.5 })]
    [InlineData(-1.05, 1.05, new double[] { -1.5, -1, -0.5, 0, 0.5, 1, 1.5 })]
    [InlineData(0, 80, new double[] { 0, 20, 40, 60, 80 })]
    [InlineData(3, 3, new double[] { 2.6, 2.8, 3, 3.2, 3.4 })]
    public void Nice_GivesRoundTicksCoveringTheRange(double min, double max, double[] expected)
    {
        ChartAxis axis = ChartTicks.Nice(min, max);

        Assert.Equal(expected, axis.Values);
        Assert.True(axis.Min <= min && axis.Max >= max);
    }

    [Fact]
    public void Nice_NoFloatingPointNoise_AndSwappedLimitsAreFine()
    {
        ChartAxis axis = ChartTicks.Nice(0.3, 0);

        Assert.All(axis.Values, value => Assert.Equal(Math.Round(value, 6), value));
        Assert.Equal(0, axis.Min);
    }

    [Theory]
    [InlineData(1e-6, 2e-6)]
    [InlineData(0, 1e6)]
    [InlineData(-37, 4521)]
    public void Nice_AlwaysAboutFiveToTenTicks(double min, double max)
    {
        int count = ChartTicks.Nice(min, max).Values.Count;

        Assert.InRange(count, 3, 12);
    }

    [Fact]
    public void NonFiniteLimits_Throw()
    {
        Assert.Throws<ArgumentException>(() => ChartTicks.Nice(double.NaN, 1));
        Assert.Throws<ArgumentException>(() => ChartTicks.Nice(0, double.PositiveInfinity));
    }

    [Theory]
    [InlineData(0.5, 0.5, "0,5")]
    [InlineData(-2, 1, "−2")]
    [InlineData(0.25, 0.05, "0,25")]
    [InlineData(1200, 200, "1200")]
    [InlineData(0, 0.1, "0")]
    [InlineData(-1e-12, 0.1, "0")]
    [InlineData(0.1, 0.1, "0,1")]
    public void Label_UsesCommaAndMinusSign_WithoutTrailingZeros(double value, double step, string expected)
    {
        Assert.Equal(expected, ChartTicks.Label(value, step));
    }
}
