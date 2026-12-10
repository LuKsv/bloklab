namespace BlokLab.WinForms.Plots;

/// <summary>Chooses the axes of a line plot as the website does (<c>LineChart.OnParametersSet</c>): the data and the reference lines must fit.</summary>
public static class PlotAxes
{
    /// <summary>The axes covering the points of <paramref name="series"/> and the lines of <paramref name="annotations"/>, or null when there is nothing to draw.</summary>
    public static (PlotAxis X, PlotAxis Y)? For(IReadOnlyList<PlotSeries> series, IReadOnlyList<PlotAnnotation> annotations)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(annotations);
        (double X, double Y)[] points = [.. series.SelectMany(item => item.Points)];
        if (points.Length == 0)
        {
            return null;
        }

        double[] xs = [.. points.Select(p => p.X), .. annotations.Where(note => note.Vertical && double.IsFinite(note.Value)).Select(note => note.Value)];
        double[] ys = [.. points.Select(p => p.Y), .. annotations.Where(note => !note.Vertical && double.IsFinite(note.Value)).Select(note => note.Value)];
        double low = ys.Min();
        double high = ys.Max();
        double pad = (high - low) * 0.05;
        return (PlotTicks.Nice(xs.Min(), xs.Max()), PlotTicks.Nice(low - pad, high + pad));
    }

    /// <summary>The point of <paramref name="series"/> nearest to <paramref name="x"/> along x, or null for a series without points.</summary>
    public static (double X, double Y)? NearestPoint(PlotSeries series, double x)
    {
        ArgumentNullException.ThrowIfNull(series);
        (double X, double Y)[] points = [.. series.Points];
        return points.Length == 0 ? null : points.MinBy(p => Math.Abs(p.X - x));
    }
}
