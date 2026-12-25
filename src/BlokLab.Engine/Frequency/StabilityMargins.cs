// Biblioteki: niezmienne tablice, Complex, funkcje wymierne, pierwiastki i numeryka.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Numeric;

// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>
/// The stability margins of an open loop <c>G</c> without parameters: the gain crossover frequencies (|G(jω)| = 1) with the phase margin,
/// and the phase crossover frequencies (the phase passes an odd multiple of 180°) with the gain margin. A margin is read for the unity-feedback
/// loop <c>G/(1+G)</c> and is only a sure sign of stability for a stable open loop with one crossover of each kind.
/// </summary>
// Zapasy stabilności: fazy i modułu.
public sealed record StabilityMargins
{
    // Gęstość punktów.
    private const int PointsPerDecade = 200;

    // Konstruktor prywatny.
    private StabilityMargins(ImmutableArray<GainCrossover> gainCrossovers, ImmutableArray<PhaseCrossover> phaseCrossovers)
    {
        // Zapamiętujemy pulsacje odcięcia.
        GainCrossovers = gainCrossovers;
        // Zapamiętujemy przecięcia fazy.
        PhaseCrossovers = phaseCrossovers;
    }

    /// <summary>The gain crossovers, by increasing frequency (empty when the magnitude never crosses 0 dB).</summary>
    // Pulsacje odcięcia.
    public ImmutableArray<GainCrossover> GainCrossovers { get; }

    /// <summary>The phase crossovers, by increasing frequency (empty when the phase never reaches −180°).</summary>
    // Przecięcia fazy.
    public ImmutableArray<PhaseCrossover> PhaseCrossovers { get; }

    /// <summary>The phase margin at the lowest gain crossover in degrees, or null when there is no gain crossover.</summary>
    // Zapas fazy (pierwsze odcięcie).
    public double? PhaseMarginDegrees => GainCrossovers.IsEmpty ? null : GainCrossovers[0].PhaseMarginDegrees;

    /// <summary>The gain margin at the lowest phase crossover in dB, or null when there is no phase crossover (the gain may grow without limit).</summary>
    // Zapas modułu w dB.
    public double? GainMarginDb => PhaseCrossovers.IsEmpty ? null : PhaseCrossovers[0].GainMarginDb;

    /// <summary>The lowest gain crossover frequency, or null.</summary>
    // Pulsacja odcięcia.
    public double? GainCrossoverFrequency => GainCrossovers.IsEmpty ? null : GainCrossovers[0].Frequency;

    /// <summary>The lowest phase crossover frequency, or null.</summary>
    // Pulsacja przecięcia fazy.
    public double? PhaseCrossoverFrequency => PhaseCrossovers.IsEmpty ? null : PhaseCrossovers[0].Frequency;

    /// <summary>Whether every margin that exists is positive (a sign of a stable closed loop for a stable, minimum-phase open loop).</summary>
    // Czy wszystkie zapasy dodatnie.
    public bool AllMarginsPositive => GainCrossovers.All(c => c.PhaseMarginDegrees > 0) && PhaseCrossovers.All(c => c.GainMargin > 1);

    /// <summary>Finds the crossovers and the margins of <paramref name="openLoop"/>.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    // Liczy zapasy.
    public static StabilityMargins Of(RationalFunction openLoop)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(openLoop);
        // Bez parametrów.
        if (openLoop.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Komunikat.
            throw new ArgumentException("Zapasy stabilności liczymy tylko dla transmitancji bez parametrów.", nameof(openLoop));
        }

        // Zero.
        if (openLoop.IsZero)
        {
            // Komunikat.
            throw new ArgumentException("Transmitancja równa zero nie ma zapasów stabilności.", nameof(openLoop));
        }

        // Zakres.
        (double from, double to) = Range(openLoop);
        // Liczba punktów.
        int count = (int)Math.Ceiling(Math.Log10(to / from) * PointsPerDecade) + 1;
        // Pulsacje.
        double[] omega = [.. Enumerable.Range(0, count).Select(i => from * Math.Pow(to / from, (double)i / (count - 1)))];
        // Wartości G(jω).
        Complex[] values = [.. omega.Select(w => FrequencyResponse.At(openLoop, w))];

        // Odcięcia.
        List<GainCrossover> gain = [];
        // Przecięcia fazy.
        List<PhaseCrossover> phase = [];

        // The magnitude crosses 1 (0 dB).
        foreach ((int low, int high) in SignChanges(count, i => IsUsable(values[i]) ? Significant(values[i].Magnitude - 1, 1) : null))
        {
            // Dokładna pulsacja |G| = 1.
            double root = Bisect(omega[low], omega[high], w => FrequencyResponse.At(openLoop, w).Magnitude - 1);
            // Odcięcie z zapasem fazy.
            gain.Add(new GainCrossover(root, PhaseMargin(openLoop, root)));
        }

        // Im G changes sign on the negative real half: the phase passes 180° (mod 360). A transfer whose Im G is zero everywhere
        // (a double integrator, a pure gain) has no single crossover frequency and gives none.
        foreach ((int low, int high) in SignChanges(count, i => IsUsable(values[i]) ? Significant(values[i].Imaginary, values[i].Magnitude) : null))
        {
            // Tylko po ujemnej stronie osi rzeczywistej.
            if (values[low].Real < 0 && values[high].Real < 0)
            {
                // Dokładna pulsacja Im G = 0.
                double root = Bisect(omega[low], omega[high], w => FrequencyResponse.At(openLoop, w).Imaginary);
                // Przecięcie z zapasem modułu.
                phase.Add(new PhaseCrossover(root, 1 / FrequencyResponse.At(openLoop, root).Magnitude));
            }
        }

        // Zapasy.
        return new StabilityMargins([.. gain], [.. phase]);
    }

    // The sign of a value (1, -1) when it is larger than rounding noise of the given size, otherwise 0 (a zero is skipped when looking for changes).
    private static int Significant(double value, double scale) => Math.Abs(value) <= 1e-12 * Math.Max(scale, 1e-300) ? 0 : Math.Sign(value);

    // Pairs of indexes between which the sign changes; zeros in between (and unusable points, given as null) are skipped.
    private static IEnumerable<(int Low, int High)> SignChanges(int count, Func<int, int?> sign)
    {
        // Ostatni znak.
        int? last = null;
        // Jego indeks.
        int lastIndex = 0;
        // Każdy punkt.
        for (int i = 0; i < count; i++)
        {
            // Znak.
            int? current = sign(i);
            // Punkt nieużywalny.
            if (current is null)
            {
                // Zapominamy znak.
                last = null;
                // Dalej.
                continue;
            }

            // Zero.
            if (current == 0)
            {
                // Dalej.
                continue;
            }

            // Zmiana znaku.
            if (last is not null && last != current)
            {
                // Para indeksów.
                yield return (lastIndex, i);
            }

            // Nowy ostatni znak.
            last = current;
            // Jego indeks.
            lastIndex = i;
        }
    }

    // The phase margin 180° + φ with the phase brought into -180°…180°.
    private static double PhaseMargin(RationalFunction openLoop, double omega)
    {
        // 180° + faza.
        double margin = FrequencyResponse.PhaseDegreesAt(openLoop, omega) + 180;
        // Do przedziału −180°…180°.
        margin -= 360 * Math.Floor((margin + 180) / 360);
        // Zapas.
        return margin;
    }

    // The search range: the range of the poles and zeros, widened so that a crossover far above or below them is still found.
    private static (double From, double To) Range(RationalFunction openLoop)
    {
        // Zakres biegunów i zer.
        (double from, double to) = FrequencyResponse.Range(openLoop);
        // Wzmocnienie.
        double gain = Math.Abs(BodeAsymptotes.Of(openLoop).Gain.ToDouble());
        // Rozszerzenie.
        double widen = Math.Max(1, Math.Max(gain, 1 / gain));
        // Szerszy zakres.
        return (from / (10 * widen), to * 10 * widen);
    }

    // Czy wartość jest skończona.
    private static bool IsUsable(Complex value) => double.IsFinite(value.Real) && double.IsFinite(value.Imaginary);

    // The zero of a function with different signs at the ends of the interval, by bisection on the logarithm of ω.
    private static double Bisect(double low, double high, Func<double, double> function)
    {
        // Lewy koniec (logarytm).
        double a = Math.Log(low);
        // Prawy koniec.
        double b = Math.Log(high);
        // Wartość na lewym końcu.
        double fa = function(low);
        // Bisekcja.
        for (int step = 0; step < 100; step++)
        {
            // Środek.
            double middle = (a + b) / 2;
            // Wartość w środku.
            double fm = function(Math.Exp(middle));
            // Trafione zero.
            if (fm == 0)
            {
                // Wynik.
                return Math.Exp(middle);
            }

            // Ten sam znak co lewy koniec.
            if (Math.Sign(fm) == Math.Sign(fa))
            {
                // Zawężamy z lewej.
                a = middle;
                // Nowa wartość.
                fa = fm;
            }
            // Inny znak.
            else
            {
                // Zawężamy z prawej.
                b = middle;
            }
        }

        // Środek przedziału.
        return Math.Exp((a + b) / 2);
    }
}
