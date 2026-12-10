using System.Globalization;

namespace BlokLab.Web.Components.Charts;

/// <summary>"Nice" axis ticks (1, 2, 5 × 10ⁿ) and their Polish labels; pure C#, shared by all charts.</summary>
public static class ChartTicks
{
    /// <summary>Tick values covering <paramref name="min"/>..<paramref name="max"/>; the first is ≤ min and the last ≥ max.</summary>
    /// <param name="min">Lowest value to show.</param>
    /// <param name="max">Highest value to show.</param>
    /// <param name="target">Wished number of intervals (the result has about that many).</param>
    public static ChartAxis Nice(double min, double max, int target = 5)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max))
        {
            throw new ArgumentException("Axis limits must be finite numbers.");
        }

        if (max < min)
        {
            (min, max) = (max, min);
        }

        if (max - min < 1e-12 * Math.Max(1, Math.Abs(max)))
        {
            double centre = (min + max) / 2;
            double half = centre == 0 ? 1 : Math.Abs(centre) * 0.1;
            min = centre - half;
            max = centre + half;
        }

        double step = NiceStep((max - min) / Math.Max(1, target));
        double first = Math.Floor((min / step) + 1e-9) * step;
        double last = Math.Ceiling((max / step) - 1e-9) * step;
        int count = (int)Math.Round((last - first) / step) + 1;
        double[] values = new double[count];
        for (int i = 0; i < count; i++)
        {
            // Multiplying an integer index keeps 0,1 + 0,2 style noise out of the labels.
            values[i] = Clean((Math.Round(first / step) + i) * step, step);
        }

        return new ChartAxis(values, step);
    }

    /// <summary>The value as an axis label: a comma, no trailing zeros, no "-0" and a real minus sign.</summary>
    public static string Label(double value, double step)
    {
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 0, 10);
        string text = Math.Abs(Clean(value, step)).ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture).Replace('.', ',');
        return value < 0 && text != "0" ? "−" + text : text;
    }

    private static double NiceStep(double raw)
    {
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double fraction = raw / magnitude;
        double nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10;
        return nice * magnitude;
    }

    private static double Clean(double value, double step)
    {
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9) + 1, 0, 12);
        double rounded = Math.Round(value, decimals);
        return rounded == 0 ? 0 : rounded;
    }
}
