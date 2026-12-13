using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Frequency;

/// <summary>
/// The stability margins of an open loop <c>G</c> without parameters: the gain crossover frequencies (|G(jω)| = 1) with the phase margin,
/// and the phase crossover frequencies (the phase passes an odd multiple of 180°) with the gain margin. A margin is read for the unity-feedback
/// loop <c>G/(1+G)</c> and is only a sure sign of stability for a stable open loop with one crossover of each kind.
/// </summary>
public sealed record StabilityMargins
{
    private const int PointsPerDecade = 200;

    private StabilityMargins(ImmutableArray<GainCrossover> gainCrossovers, ImmutableArray<PhaseCrossover> phaseCrossovers)
    {
        GainCrossovers = gainCrossovers;
        PhaseCrossovers = phaseCrossovers;
    }

    /// <summary>The gain crossovers, by increasing frequency (empty when the magnitude never crosses 0 dB).</summary>
    public ImmutableArray<GainCrossover> GainCrossovers { get; }

    /// <summary>The phase crossovers, by increasing frequency (empty when the phase never reaches −180°).</summary>
    public ImmutableArray<PhaseCrossover> PhaseCrossovers { get; }

    /// <summary>The phase margin at the lowest gain crossover in degrees, or null when there is no gain crossover.</summary>
    public double? PhaseMarginDegrees => GainCrossovers.IsEmpty ? null : GainCrossovers[0].PhaseMarginDegrees;

    /// <summary>The gain margin at the lowest phase crossover in dB, or null when there is no phase crossover (the gain may grow without limit).</summary>
    public double? GainMarginDb => PhaseCrossovers.IsEmpty ? null : PhaseCrossovers[0].GainMarginDb;

    /// <summary>The lowest gain crossover frequency, or null.</summary>
    public double? GainCrossoverFrequency => GainCrossovers.IsEmpty ? null : GainCrossovers[0].Frequency;

    /// <summary>The lowest phase crossover frequency, or null.</summary>
    public double? PhaseCrossoverFrequency => PhaseCrossovers.IsEmpty ? null : PhaseCrossovers[0].Frequency;

    /// <summary>Whether every margin that exists is positive (a sign of a stable closed loop for a stable, minimum-phase open loop).</summary>
    public bool AllMarginsPositive => GainCrossovers.All(c => c.PhaseMarginDegrees > 0) && PhaseCrossovers.All(c => c.GainMargin > 1);

    /// <summary>Finds the crossovers and the margins of <paramref name="openLoop"/>.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    public static StabilityMargins Of(RationalFunction openLoop)
    {
        ArgumentNullException.ThrowIfNull(openLoop);
        if (openLoop.Variables.Any(symbol => symbol != Symbol.S))
        {
            throw new ArgumentException("Zapasy stabilności liczymy tylko dla transmitancji bez parametrów.", nameof(openLoop));
        }

        if (openLoop.IsZero)
        {
            throw new ArgumentException("Transmitancja równa zero nie ma zapasów stabilności.", nameof(openLoop));
        }

        (double from, double to) = Range(openLoop);
        int count = (int)Math.Ceiling(Math.Log10(to / from) * PointsPerDecade) + 1;
        double[] omega = [.. Enumerable.Range(0, count).Select(i => from * Math.Pow(to / from, (double)i / (count - 1)))];
        Complex[] values = [.. omega.Select(w => FrequencyResponse.At(openLoop, w))];

        List<GainCrossover> gain = [];
        List<PhaseCrossover> phase = [];

        // The magnitude crosses 1 (0 dB).
        foreach ((int low, int high) in SignChanges(count, i => IsUsable(values[i]) ? Significant(values[i].Magnitude - 1, 1) : null))
        {
            double root = Bisect(omega[low], omega[high], w => FrequencyResponse.At(openLoop, w).Magnitude - 1);
            gain.Add(new GainCrossover(root, PhaseMargin(openLoop, root)));
        }

        // Im G changes sign on the negative real half: the phase passes 180° (mod 360). A transfer whose Im G is zero everywhere
        // (a double integrator, a pure gain) has no single crossover frequency and gives none.
        foreach ((int low, int high) in SignChanges(count, i => IsUsable(values[i]) ? Significant(values[i].Imaginary, values[i].Magnitude) : null))
        {
            if (values[low].Real < 0 && values[high].Real < 0)
            {
                double root = Bisect(omega[low], omega[high], w => FrequencyResponse.At(openLoop, w).Imaginary);
                phase.Add(new PhaseCrossover(root, 1 / FrequencyResponse.At(openLoop, root).Magnitude));
            }
        }

        return new StabilityMargins([.. gain], [.. phase]);
    }

    // The sign of a value (1, -1) when it is larger than rounding noise of the given size, otherwise 0 (a zero is skipped when looking for changes).
    private static int Significant(double value, double scale) => Math.Abs(value) <= 1e-12 * Math.Max(scale, 1e-300) ? 0 : Math.Sign(value);

    // Pairs of indexes between which the sign changes; zeros in between (and unusable points, given as null) are skipped.
    private static IEnumerable<(int Low, int High)> SignChanges(int count, Func<int, int?> sign)
    {
        int? last = null;
        int lastIndex = 0;
        for (int i = 0; i < count; i++)
        {
            int? current = sign(i);
            if (current is null)
            {
                last = null;
                continue;
            }

            if (current == 0)
            {
                continue;
            }

            if (last is not null && last != current)
            {
                yield return (lastIndex, i);
            }

            last = current;
            lastIndex = i;
        }
    }

    // The phase margin 180° + φ with the phase brought into -180°…180°.
    private static double PhaseMargin(RationalFunction openLoop, double omega)
    {
        double margin = FrequencyResponse.PhaseDegreesAt(openLoop, omega) + 180;
        margin -= 360 * Math.Floor((margin + 180) / 360);
        return margin;
    }

    // The search range: the range of the poles and zeros, widened so that a crossover far above or below them is still found.
    private static (double From, double To) Range(RationalFunction openLoop)
    {
        (double from, double to) = FrequencyResponse.Range(openLoop);
        double gain = Math.Abs(BodeAsymptotes.Of(openLoop).Gain.ToDouble());
        double widen = Math.Max(1, Math.Max(gain, 1 / gain));
        return (from / (10 * widen), to * 10 * widen);
    }

    private static bool IsUsable(Complex value) => double.IsFinite(value.Real) && double.IsFinite(value.Imaginary);

    // The zero of a function with different signs at the ends of the interval, by bisection on the logarithm of ω.
    private static double Bisect(double low, double high, Func<double, double> function)
    {
        double a = Math.Log(low);
        double b = Math.Log(high);
        double fa = function(low);
        for (int step = 0; step < 100; step++)
        {
            double middle = (a + b) / 2;
            double fm = function(Math.Exp(middle));
            if (fm == 0)
            {
                return Math.Exp(middle);
            }

            if (Math.Sign(fm) == Math.Sign(fa))
            {
                a = middle;
                fa = fm;
            }
            else
            {
                b = middle;
            }
        }

        return Math.Exp((a + b) / 2);
    }
}
