// Biblioteki: kod diagnostyczny, kolekcje niezmienne, formatowanie, algebra, wartości, pierwiastki i funkcje czasu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw obliczeń przybliżonych (tu wolno używać double).
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The plot of an exact response for numeric values of its parameters (ELE-019): which parameters it needs, how long the
/// time axis should be (five of the slowest time constants), the values typed by the student and the samples.
/// </summary>
// Wykres odpowiedzi po podstawieniu wartości parametrów.
public static class ResponsePlot
{
    /// <summary>The number of samples of a plot.</summary>
    // Liczba próbek wykresu.
    public const int SampleCount = 241;

    /// <summary>The parameters of the response (symbols of its coefficients, rates and frequencies), sorted by name.</summary>
    // Parametry odpowiedzi posortowane po nazwie.
    public static ImmutableArray<string> Parameters(TimeExpr response)
    {
        // Odpowiedź musi być podana.
        ArgumentNullException.ThrowIfNull(response);
        // Symbole wszystkich wielkości fal bez pierwiastków liczb.
        return [.. response.Terms.OfType<TimeWave>()
            .SelectMany(wave => new[] { wave.Coefficient, wave.Rate, wave.Frequency })
            .SelectMany(value => value.Numerator.Variables.Concat(value.Denominator.Variables))
            .Where(symbol => !Surds.IsSurd(symbol))
            .Select(symbol => symbol.Name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The end of the time axis: five of the slowest time constants, a few periods without damping, otherwise 10.</summary>
    // Koniec osi czasu.
    public static double EndTime(TimeExpr response, IReadOnlyDictionary<string, double> values)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(response);
        // Wartości muszą być podane.
        ArgumentNullException.ThrowIfNull(values);
        // Najdłuższy czas spośród fal.
        double longest = 0;
        // Każda fala.
        foreach (TimeWave wave in response.Terms.OfType<TimeWave>())
        {
            // Wykładnik zaniku.
            double rate = TimeSamples.Number(wave.Rate, values);
            // Pulsacja.
            double frequency = wave.Shape == WaveShape.Plain ? 0 : Math.Abs(TimeSamples.Number(wave.Frequency, values));
            // Zanik: pięć stałych czasowych.
            if (rate < 0)
            {
                // Pięć stałych.
                longest = Math.Max(longest, 5 / -rate);
            }

            // Drganie: trzy okresy.
            if (frequency > 0)
            {
                // Trzy okresy.
                longest = Math.Max(longest, 3 * 2 * Math.PI / frequency);
            }
        }

        // Rozsądny zakres.
        return longest > 0 && double.IsFinite(longest) ? Math.Clamp(longest, 0.01, 10000) : 10;
    }

    /// <summary>Reads the value of a parameter: a number, a fraction or a decimal; false with a message in Polish.</summary>
    // Odczyt wartości parametru.
    public static bool TryValue(string name, string text, out double value, [NotNullWhen(false)] out string? error)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(text);
        // Bez wartości na start.
        value = 0;
        // Odczyt może się nie udać.
        try
        {
            // Wartość dokładna.
            RationalFunction exact = BlockValues.Parse(text.Trim().Replace(',', '.'));
            // Musi być liczbą.
            if (exact.Numerator.Variables.Count == 0 && exact.Denominator.Variables.Count == 0)
            {
                // Liczba.
                value = TimeSamples.Number(exact);
                // Bez błędu.
                error = null;
                // Dobrze.
                return true;
            }
        }
        // Zły tekst: komunikat niżej.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
        {
            // Dalej komunikat.
            value = 0;
        }

        // Komunikat.
        error = string.Create(CultureInfo.InvariantCulture, $"Wpisz liczbę jako wartość {name} (np. 1, 0,5 albo 1/2).");
        // Źle.
        return false;
    }

    /// <summary>The samples of the response on [0, end] for the values.</summary>
    // Próbki odpowiedzi.
    public static IReadOnlyList<(double Time, double Value)> Sample(TimeExpr response, IReadOnlyDictionary<string, double> values) =>
        // Próbki na całej osi.
        TimeSamples.Sample(response, EndTime(response, values), SampleCount, values);
}
