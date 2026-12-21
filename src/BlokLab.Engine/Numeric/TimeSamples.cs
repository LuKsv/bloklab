using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// A function of time in numbers (LTR-005): the value at any t and samples for a plot. Square roots are computed, parameters
/// take the given values; impulses have no value at a point and are left out.
/// </summary>
public static class TimeSamples
{
    private static readonly IReadOnlyDictionary<string, double> NoParameters = new Dictionary<string, double>(StringComparer.Ordinal);

    /// <summary>f(t); a delayed term counts from t = τ on (the value right after the jump).</summary>
    public static double ValueAt(TimeExpr function, double t, IReadOnlyDictionary<string, double>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(function);
        parameters ??= NoParameters;
        double sum = 0;
        foreach (TimeWave wave in function.Terms.OfType<TimeWave>())
        {
            double u = t - wave.Delay.ToDouble();
            if (u < 0)
            {
                continue;
            }

            double value = Number(wave.Coefficient, parameters) * Math.Pow(u, wave.Power) * Math.Exp(Number(wave.Rate, parameters) * u);
            double angle = wave.Shape == WaveShape.Plain ? 0 : Number(wave.Frequency, parameters) * u;
            sum += wave.Shape switch
            {
                WaveShape.Sine => value * Math.Sin(angle),
                WaveShape.Cosine => value * Math.Cos(angle),
                WaveShape.HyperbolicSine => value * Math.Sinh(angle),
                WaveShape.HyperbolicCosine => value * Math.Cosh(angle),
                _ => value,
            };
        }

        return sum;
    }

    /// <summary><paramref name="count"/> evenly spaced samples (t, f(t)) from 0 to <paramref name="end"/>, both included.</summary>
    public static IReadOnlyList<(double Time, double Value)> Sample(TimeExpr function, double end, int count, IReadOnlyDictionary<string, double>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 2);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(end);
        var samples = new (double, double)[count];
        for (int i = 0; i < count; i++)
        {
            double t = end * i / (count - 1);
            samples[i] = (t, ValueAt(function, t, parameters));
        }

        return samples;
    }

    /// <summary>A number with roots and parameters as a double; a parameter without a value is an error.</summary>
    public static double Number(RationalFunction value, IReadOnlyDictionary<string, double>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        parameters ??= NoParameters;
        double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, factor) =>
            product * Math.Pow(Base(factor.Symbol, parameters), factor.Exponent)));
        return Of(value.Numerator) / Of(value.Denominator);
    }

    private static double Base(Symbol symbol, IReadOnlyDictionary<string, double> parameters) =>
        Surds.RadicandOf(symbol) is { } radicand ? Math.Sqrt((double)radicand)
            : parameters.TryGetValue(symbol.Name, out double value) ? value
            : throw new ArgumentException($"The parameter {symbol.Name} has no value.", nameof(parameters));
}
