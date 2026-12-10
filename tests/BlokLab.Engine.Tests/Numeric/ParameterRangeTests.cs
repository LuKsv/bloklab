using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class ParameterRangeTests
{
    [Theory]
    [InlineData(4, 0, 10, 0.1)]
    [InlineData(1, 0, 2, 0.02)]
    [InlineData(0.3, 0, 1, 0.01)]
    [InlineData(120, 0, 500, 5)]
    [InlineData(-4, -10, 0, 0.1)]
    [InlineData(0, -1, 1, 0.01)]
    public void For_GivesARangeAroundTheValue(double value, double min, double max, double step)
    {
        ParameterRange range = ParameterRange.For(value);

        Assert.Equal((min, max, step), (range.Min, range.Max, range.Step), new Comparer());
        Assert.True(range.Contains(value));
    }

    [Theory]
    [InlineData(4, 5.25, "5.3")]
    [InlineData(1, 0.5, "0.5")]
    [InlineData(120, 17, "17")]
    [InlineData(0.3, 0.123, "0.12")]
    public void Text_RoundsToTheStep_WithADot_AndNoTrailingZeros(double sliderValue, double position, string expected)
    {
        Assert.Equal(expected, ParameterRange.For(sliderValue).Text(position));
    }

    [Fact]
    public void NonFiniteValue_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => ParameterRange.For(double.NaN));
    }

    [Fact]
    public void Contains_IsFalseOutside()
    {
        Assert.False(ParameterRange.For(4).Contains(11));
        Assert.False(ParameterRange.For(4).Contains(-0.5));
    }

    private sealed class Comparer : IEqualityComparer<(double, double, double)>
    {
        public bool Equals((double, double, double) x, (double, double, double) y) =>
            Math.Abs(x.Item1 - y.Item1) < 1e-9 && Math.Abs(x.Item2 - y.Item2) < 1e-9 && Math.Abs(x.Item3 - y.Item3) < 1e-9;

        public int GetHashCode((double, double, double) obj) => obj.GetHashCode();
    }
}
