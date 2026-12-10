namespace BlokLab.Web.Components.Charts;

/// <summary>One line of a <see cref="LineChart"/>: a name for the legend and the points (equal lengths).</summary>
public sealed record ChartSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y)
{
    /// <summary>The points that can be drawn (finite coordinates).</summary>
    public IEnumerable<(double X, double Y)> Points => X.Zip(Y).Where(p => double.IsFinite(p.First) && double.IsFinite(p.Second));
}
