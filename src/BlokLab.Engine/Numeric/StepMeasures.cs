using BlokLab.Algebra;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// Measures of a step response that settles at a non-zero value: steady value, overshoot (%), peak time,
/// rise time (10–90 %) and settling time (±2 %), read from the simulated samples with linear interpolation.
/// </summary>
public sealed record StepMeasures
{
    /// <summary>Half-width of the settling band, as a fraction of the steady value.</summary>
    public const double SettlingBand = 0.02;

    private StepMeasures(double finalValue, double overshootPercent, double peakTime, double? riseTime, double? settlingTime)
    {
        FinalValue = finalValue;
        OvershootPercent = overshootPercent;
        PeakTime = peakTime;
        RiseTime = riseTime;
        SettlingTime = settlingTime;
    }

    /// <summary>The steady value.</summary>
    public double FinalValue { get; }

    /// <summary>How far the response goes past the steady value, in percent of it (0 when it does not).</summary>
    public double OvershootPercent { get; }

    /// <summary>When the response is farthest past the steady value (the time of the largest overshoot; of the end of the rise when there is none).</summary>
    public double PeakTime { get; }

    /// <summary>Time from 10 % to 90 % of the steady value, or null when the response never gets there.</summary>
    public double? RiseTime { get; }

    /// <summary>Last time the response is outside ±2 % of the steady value (0 if never), or null when it has not settled in the horizon.</summary>
    public double? SettlingTime { get; }

    /// <summary>Why there are no measures (unstable, integrating, zero steady value, no samples), or null.</summary>
    public string? Message { get; private init; }

    /// <summary>True when the measures exist.</summary>
    public bool IsAvailable => Message is null;

    /// <summary>Measures a response of a transfer; the steady value comes from the final value theorem.</summary>
    public static StepMeasures Of(RationalFunction transfer, StepResponse response)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        ArgumentNullException.ThrowIfNull(response);
        if (response.Message is not null || response.Times.Length < 2)
        {
            return Unavailable(response.Message ?? "Brak odpowiedzi skokowej do zmierzenia.");
        }

        StaticGain gain = StaticGain.Of(transfer);
        if (gain.FinalValue is not { } exact)
        {
            return Unavailable(gain.FinalValueReason ?? "Odpowiedź nie ustala się.");
        }

        double final = exact.ToDouble();
        if (final == 0)
        {
            return Unavailable("Wartość ustalona jest równa 0, więc miary procentowe nie mają sensu.");
        }

        // Work with the response normalised so that the steady value is 1.
        double[] t = [.. response.Times];
        double[] y = [.. response.Values.Select(v => v / final)];

        int peak = 0;
        for (int i = 1; i < y.Length; i++)
        {
            if (y[i] > y[peak])
            {
                peak = i;
            }
        }

        double overshoot = Math.Max(0, y[peak] - 1) * 100;
        double? rise = Crossing(t, y, 0.9) is { } up && Crossing(t, y, 0.1) is { } start ? up - start : null;
        return new StepMeasures(final, overshoot, t[peak], rise, SettlingTimeOf(t, y));
    }

    private static StepMeasures Unavailable(string message) => new(0, 0, 0, null, null) { Message = message };

    // First time the normalised response reaches the level (linear interpolation between samples).
    private static double? Crossing(double[] t, double[] y, double level)
    {
        if (y[0] >= level)
        {
            return t[0];
        }

        for (int i = 1; i < y.Length; i++)
        {
            if (y[i] >= level)
            {
                return t[i - 1] + ((level - y[i - 1]) / (y[i] - y[i - 1]) * (t[i] - t[i - 1]));
            }
        }

        return null;
    }

    private static double? SettlingTimeOf(double[] t, double[] y)
    {
        int last = -1;
        for (int i = 0; i < y.Length; i++)
        {
            if (Math.Abs(y[i] - 1) > SettlingBand)
            {
                last = i;
            }
        }

        if (last < 0)
        {
            return 0;
        }

        if (last == y.Length - 1)
        {
            return null;
        }

        // Interpolate the crossing of the band edge between the last outside sample and the next one.
        double edge = y[last] > 1 ? 1 + SettlingBand : 1 - SettlingBand;
        double fraction = (y[last] - edge) / (y[last] - y[last + 1]);
        return t[last] + (fraction * (t[last + 1] - t[last]));
    }
}
