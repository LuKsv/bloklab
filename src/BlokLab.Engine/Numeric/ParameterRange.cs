using System.Globalization;

namespace BlokLab.Engine.Numeric;

/// <summary>Range and step of a slider for a numeric parameter, chosen from its current value (1, 2, 5 × 10ⁿ).</summary>
public sealed record ParameterRange(double Min, double Max, double Step)
{
    /// <summary>The range for <paramref name="value"/>: from 0 to about twice the value (a negative value mirrors it; 0 gives −1…1).</summary>
    public static ParameterRange For(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("A slider needs a finite value.", nameof(value));
        }

        if (value == 0)
        {
            return new ParameterRange(-1, 1, 0.01);
        }

        double top = NiceAtLeast(2 * Math.Abs(value));
        double step = NiceAtMost(top / 100);
        return value > 0 ? new ParameterRange(0, top, step) : new ParameterRange(-top, 0, step);
    }

    /// <summary>Whether <paramref name="value"/> is inside the range.</summary>
    public bool Contains(double value) => value >= Min - 1e-12 && value <= Max + 1e-12;

    /// <summary>The value as text for a parameter: rounded to the step, a dot, no trailing zeros.</summary>
    public string Text(double value)
    {
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(Step) - 1e-9), 0, 10);
        return Math.Round(value, decimals, MidpointRounding.AwayFromZero).ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture);
    }

    private static double NiceAtLeast(double x)
    {
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(x)));
        double fraction = x / magnitude;
        return (fraction <= 1 + 1e-9 ? 1 : fraction <= 2 + 1e-9 ? 2 : fraction <= 5 + 1e-9 ? 5 : 10) * magnitude;
    }

    private static double NiceAtMost(double x)
    {
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(x)));
        double fraction = x / magnitude;
        return (fraction >= 5 - 1e-9 ? 5 : fraction >= 2 - 1e-9 ? 2 : 1) * magnitude;
    }
}
