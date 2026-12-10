namespace BlokLab.Web.Components.Charts;

/// <summary>The ticks of one axis: values, the step between them and the covered range.</summary>
public sealed record ChartAxis(IReadOnlyList<double> Values, double Step)
{
    /// <summary>The first tick.</summary>
    public double Min => Values[0];

    /// <summary>The last tick.</summary>
    public double Max => Values[^1];

    /// <summary>Maps a value to 0..1 along the axis.</summary>
    public double Fraction(double value) => (value - Min) / (Max - Min);
}
