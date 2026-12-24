// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>A labelled reference line on a chart: horizontal at a value of y, or vertical at a value of x.</summary>
// Rekord opisu na wykresie (linia pionowa albo pozioma z napisem).
public sealed record PlotAnnotation(bool Vertical, double Value, string Label)
{
    /// <summary>A horizontal line at <paramref name="y"/>.</summary>
    // Linia pozioma.
    public static PlotAnnotation AtY(double y, string label) => new(false, y, label);

    /// <summary>A vertical line at <paramref name="x"/>.</summary>
    // Linia pionowa.
    public static PlotAnnotation AtX(double x, string label) => new(true, x, label);
}
