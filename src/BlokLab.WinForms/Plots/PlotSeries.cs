// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>One line of a <see cref="LineChartView"/>: a name for the legend and the points (equal lengths); <paramref name="Dots"/> draws points instead of a line.</summary>
// Rekord serii: nazwa, punkty i czy kropkami.
public sealed record PlotSeries(string Name, IReadOnlyList<double> X, IReadOnlyList<double> Y, bool Dots = false)
{
    /// <summary>The points that can be drawn (finite coordinates).</summary>
    // Punkty skończone.
    public IEnumerable<(double X, double Y)> Points => X.Zip(Y).Where(p => double.IsFinite(p.First) && double.IsFinite(p.Second));
}
