// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>One line of a <see cref="LineChartView"/>: a name for the legend and the points (equal lengths).</summary>
// Rekord serii: nazwa i punkty.
public sealed record PlotSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y)
{
    /// <summary>The points that can be drawn (finite coordinates).</summary>
    // Punkty skończone.
    public IEnumerable<(double X, double Y)> Points => X.Zip(Y).Where(p => double.IsFinite(p.First) && double.IsFinite(p.Second));
}
