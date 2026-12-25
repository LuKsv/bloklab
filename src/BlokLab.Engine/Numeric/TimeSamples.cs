// Biblioteki: funkcje wymierne, równania i funkcje czasu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// A function of time in numbers (LTR-005): the value at any t and samples for a plot. Square roots are computed, parameters
/// take the given values; impulses have no value at a point and are left out.
/// </summary>
// Wartości funkcji czasu w punktach (do wykresów).
public static class TimeSamples
{
    // Pusty słownik parametrów.
    private static readonly IReadOnlyDictionary<string, double> NoParameters = new Dictionary<string, double>(StringComparer.Ordinal);

    /// <summary>f(t); a delayed term counts from t = τ on (the value right after the jump).</summary>
    // Wartość funkcji czasu w chwili t z podanymi parametrami.
    public static double ValueAt(TimeExpr function, double t, IReadOnlyDictionary<string, double>? parameters = null)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Bez parametrów pusty słownik.
        parameters ??= NoParameters;
        // Suma składników.
        double sum = 0;
        // Dla każdej fali (impulsy pomijamy).
        foreach (TimeWave wave in function.Terms.OfType<TimeWave>())
        {
            // Czas od opóźnienia.
            double u = t - wave.Delay.ToDouble();
            // Przed opóźnieniem fala jest zerem.
            if (u < 0)
            {
                // Dalej.
                continue;
            }

            // c·uᵐ·e^(au).
            double value = Number(wave.Coefficient, parameters) * Math.Pow(u, wave.Power) * Math.Exp(Number(wave.Rate, parameters) * u);
            // Argument ωu (dla fal bez funkcji okresowej 0).
            double angle = wave.Shape == WaveShape.Plain ? 0 : Number(wave.Frequency, parameters) * u;
            // Mnożymy przez funkcję fali.
            sum += wave.Shape switch
            {
                // Sinus.
                WaveShape.Sine => value * Math.Sin(angle),
                // Cosinus.
                WaveShape.Cosine => value * Math.Cos(angle),
                // Sinus hiperboliczny.
                WaveShape.HyperbolicSine => value * Math.Sinh(angle),
                // Cosinus hiperboliczny.
                WaveShape.HyperbolicCosine => value * Math.Cosh(angle),
                // Bez funkcji.
                _ => value,
            };
        }

        // Wartość.
        return sum;
    }

    /// <summary><paramref name="count"/> evenly spaced samples (t, f(t)) from 0 to <paramref name="end"/>, both included.</summary>
    // Równomierne próbki od 0 do end.
    public static IReadOnlyList<(double Time, double Value)> Sample(TimeExpr function, double end, int count, IReadOnlyDictionary<string, double>? parameters = null)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Co najmniej dwie próbki.
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 2);
        // Koniec dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(end);
        // Tablica próbek.
        var samples = new (double, double)[count];
        // Dla każdej próbki.
        for (int i = 0; i < count; i++)
        {
            // Chwila.
            double t = end * i / (count - 1);
            // Chwila i wartość.
            samples[i] = (t, ValueAt(function, t, parameters));
        }

        // Zwracamy próbki.
        return samples;
    }

    /// <summary>A number with roots and parameters as a double; a parameter without a value is an error.</summary>
    // Wartość liczbowa funkcji wymiernej z parametrami.
    public static double Number(RationalFunction value, IReadOnlyDictionary<string, double>? parameters = null)
    {
        // Wartość musi być podana.
        ArgumentNullException.ThrowIfNull(value);
        // Bez parametrów pusty słownik.
        parameters ??= NoParameters;
        // Wartość wielomianu: suma współczynnik·iloczyn potęg.
        double Of(Polynomial p) => p.Terms.Sum(term => term.Coefficient.ToDouble() * term.Monomial.Factors.Aggregate(1.0, (product, factor) =>
            product * Math.Pow(Base(factor.Symbol, parameters), factor.Exponent)));
        // Licznik przez mianownik.
        return Of(value.Numerator) / Of(value.Denominator);
    }

    // Wartość symbolu: pierwiastek albo parametr (błąd, gdy brak).
    private static double Base(Symbol symbol, IReadOnlyDictionary<string, double> parameters) =>
        Surds.RadicandOf(symbol) is { } radicand ? Math.Sqrt((double)radicand)
            : parameters.TryGetValue(symbol.Name, out double value) ? value
            : throw new ArgumentException($"The parameter {symbol.Name} has no value.", nameof(parameters));
}
