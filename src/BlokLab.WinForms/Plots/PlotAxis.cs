// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>
/// The ticks of one axis: values, the step between them and the covered range. A logarithmic axis has the powers of ten as ticks
/// (its <see cref="Step"/> is the smallest tick, only for writing the labels) and maps values by their decimal logarithm.
/// </summary>
// Rekord osi: podziałka, krok, logarytmiczna.
public sealed record PlotAxis(IReadOnlyList<double> Values, double Step, bool Logarithmic = false)
{
    /// <summary>The first tick.</summary>
    // Początek.
    public double Min => Values[0];

    /// <summary>The last tick.</summary>
    // Koniec.
    public double Max => Values[^1];

    /// <summary>Maps a value to 0..1 along the axis.</summary>
    // Ułamek długości osi dla wartości.
    public double Fraction(double value) =>
        Logarithmic ? (Math.Log10(value) - Math.Log10(Min)) / (Math.Log10(Max) - Math.Log10(Min)) : (value - Min) / (Max - Min);

    /// <summary>The value at the position <paramref name="fraction"/> (0..1) along the axis; the inverse of <see cref="Fraction"/>.</summary>
    // Wartość dla ułamka długości.
    public double ValueAt(double fraction) =>
        Logarithmic ? Math.Pow(10, Math.Log10(Min) + (fraction * (Math.Log10(Max) - Math.Log10(Min)))) : Min + (fraction * (Max - Min));
}
