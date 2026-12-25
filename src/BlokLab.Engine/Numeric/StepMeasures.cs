// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// Measures of a step response that settles at a non-zero value: steady value, overshoot (%), peak time,
/// rise time (10–90 %) and settling time (±2 %), read from the simulated samples with linear interpolation.
/// </summary>
// Miary odpowiedzi skokowej: przeregulowanie, czas szczytu, narastania i ustalania.
public sealed record StepMeasures
{
    /// <summary>Half-width of the settling band, as a fraction of the steady value.</summary>
    // Pasmo ustalania ±2%.
    public const double SettlingBand = 0.02;

    // Konstruktor prywatny: obiekty tylko z metody Of.
    private StepMeasures(double finalValue, double overshootPercent, double peakTime, double? riseTime, double? settlingTime)
    {
        // Zapamiętujemy wartość ustaloną.
        FinalValue = finalValue;
        // Zapamiętujemy przeregulowanie.
        OvershootPercent = overshootPercent;
        // Zapamiętujemy czas szczytu.
        PeakTime = peakTime;
        // Zapamiętujemy czas narastania.
        RiseTime = riseTime;
        // Zapamiętujemy czas ustalania.
        SettlingTime = settlingTime;
    }

    /// <summary>The steady value.</summary>
    // Wartość ustalona.
    public double FinalValue { get; }

    /// <summary>How far the response goes past the steady value, in percent of it (0 when it does not).</summary>
    // Przeregulowanie w procentach.
    public double OvershootPercent { get; }

    /// <summary>When the response is farthest past the steady value (the time of the largest overshoot; of the end of the rise when there is none).</summary>
    // Czas szczytu.
    public double PeakTime { get; }

    /// <summary>Time from 10 % to 90 % of the steady value, or null when the response never gets there.</summary>
    // Czas narastania 10–90% (gdy jest).
    public double? RiseTime { get; }

    /// <summary>Last time the response is outside ±2 % of the steady value (0 if never), or null when it has not settled in the horizon.</summary>
    // Czas ustalania (gdy odpowiedź wchodzi w pasmo).
    public double? SettlingTime { get; }

    /// <summary>Why there are no measures (unstable, integrating, zero steady value, no samples), or null.</summary>
    // Komunikat, gdy miar nie da się policzyć.
    public string? Message { get; private init; }

    /// <summary>True when the measures exist.</summary>
    // Czy miary są dostępne.
    public bool IsAvailable => Message is null;

    /// <summary>Measures a response of a transfer; the steady value comes from the final value theorem.</summary>
    // Liczy miary z symulacji odpowiedzi skokowej.
    public static StepMeasures Of(RationalFunction transfer, StepResponse response)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Odpowiedź musi być podana.
        ArgumentNullException.ThrowIfNull(response);
        // Bez odpowiedzi nie ma czego mierzyć.
        if (response.Message is not null || response.Times.Length < 2)
        {
            // Miary niedostępne z powodem.
            return Unavailable(response.Message ?? "Brak odpowiedzi skokowej do zmierzenia.");
        }

        // Wzmocnienie statyczne.
        StaticGain gain = StaticGain.Of(transfer);
        // Bez wartości ustalonej nie ma miar.
        if (gain.FinalValue is not { } exact)
        {
            // Miary niedostępne z powodem.
            return Unavailable(gain.FinalValueReason ?? "Odpowiedź nie ustala się.");
        }

        // Wartość ustalona jako liczba.
        double final = exact.ToDouble();
        // Zero: miary procentowe bez sensu.
        if (final == 0)
        {
            // Miary niedostępne.
            return Unavailable("Wartość ustalona jest równa 0, więc miary procentowe nie mają sensu.");
        }

        // Work with the response normalised so that the steady value is 1.
        double[] t = [.. response.Times];
        // Odpowiedź podzielona przez wartość ustaloną.
        double[] y = [.. response.Values.Select(v => v / final)];

        // Indeks szczytu.
        int peak = 0;
        // Szukamy największej wartości.
        for (int i = 1; i < y.Length; i++)
        {
            // Większa od dotychczasowej.
            if (y[i] > y[peak])
            {
                // Nowy szczyt.
                peak = i;
            }
        }

        // Przeregulowanie w procentach.
        double overshoot = Math.Max(0, y[peak] - 1) * 100;
        // Czas narastania z przejść przez 10% i 90%.
        double? rise = Crossing(t, y, 0.9) is { } up && Crossing(t, y, 0.1) is { } start ? up - start : null;
        // Gotowe miary.
        return new StepMeasures(final, overshoot, t[peak], rise, SettlingTimeOf(t, y));
    }

    // Miary niedostępne z komunikatem.
    private static StepMeasures Unavailable(string message) => new(0, 0, 0, null, null) { Message = message };

    // First time the normalised response reaches the level (linear interpolation between samples).
    private static double? Crossing(double[] t, double[] y, double level)
    {
        // Już na starcie powyżej poziomu.
        if (y[0] >= level)
        {
            // Pierwsza chwila.
            return t[0];
        }

        // Szukamy pierwszej próbki na poziomie albo wyżej.
        for (int i = 1; i < y.Length; i++)
        {
            // Osiągnęła poziom.
            if (y[i] >= level)
            {
                // Interpolacja liniowa między próbkami.
                return t[i - 1] + ((level - y[i - 1]) / (y[i] - y[i - 1]) * (t[i] - t[i - 1]));
            }
        }

        // Nigdy nie osiąga poziomu.
        return null;
    }

    // Czas ustalania: po nim odpowiedź zostaje w paśmie ±2%.
    private static double? SettlingTimeOf(double[] t, double[] y)
    {
        // Ostatnia próbka poza pasmem.
        int last = -1;
        // Przez wszystkie próbki.
        for (int i = 0; i < y.Length; i++)
        {
            // Poza pasmem.
            if (Math.Abs(y[i] - 1) > SettlingBand)
            {
                // Zapamiętujemy ją.
                last = i;
            }
        }

        // Nigdy poza pasmem: czas zero.
        if (last < 0)
        {
            // Zero.
            return 0;
        }

        // Do końca poza pasmem: odpowiedź się nie ustala.
        if (last == y.Length - 1)
        {
            // Brak czasu ustalania.
            return null;
        }

        // Interpolate the crossing of the band edge between the last outside sample and the next one.
        double edge = y[last] > 1 ? 1 + SettlingBand : 1 - SettlingBand;
        // Ułamek odcinka do brzegu pasma.
        double fraction = (y[last] - edge) / (y[last] - y[last + 1]);
        // Interpolowana chwila wejścia w pasmo.
        return t[last] + (fraction * (t[last + 1] - t[last]));
    }
}
