// Biblioteka kultury.
using System.Globalization;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>"Nice" axis ticks (1, 2, 5 × 10ⁿ) and their Polish labels; pure C#, shared by all plots.</summary>
// Podziałki osi (klasa statyczna).
public static class PlotTicks
{
    /// <summary>Tick values covering <paramref name="min"/>..<paramref name="max"/>; the first is ≤ min and the last ≥ max.</summary>
    /// <param name="min">Lowest value to show.</param>
    /// <param name="max">Highest value to show.</param>
    /// <param name="target">Wished number of intervals (the result has about that many).</param>
    // Ładna podziałka liniowa.
    public static PlotAxis Nice(double min, double max, int target = 5)
    {
        // Granice nieskończone…
        if (!double.IsFinite(min) || !double.IsFinite(max))
        {
            // …błąd programu.
            throw new ArgumentException("Axis limits must be finite numbers.");
        }

        // Odwrócone…
        if (max < min)
        {
            // …zamieniamy.
            (min, max) = (max, min);
        }

        // Zakres prawie zerowy…
        if (max - min < 1e-12 * Math.Max(1, Math.Abs(max)))
        {
            // …środek…
            double centre = (min + max) / 2;
            // …połowa…
            double half = centre == 0 ? 1 : Math.Abs(centre) * 0.1;
            // …dół…
            min = centre - half;
            // …góra.
            max = centre + half;
        }

        // Krok.
        double step = NiceStep((max - min) / Math.Max(1, target));
        // Pierwsza wartość.
        double first = Math.Floor((min / step) + 1e-9) * step;
        // Ostatnia.
        double last = Math.Ceiling((max / step) - 1e-9) * step;
        // Liczba.
        int count = (int)Math.Round((last - first) / step) + 1;
        // Wartości.
        double[] values = new double[count];
        // Dla każdej…
        for (int i = 0; i < count; i++)
        {
            // Multiplying an integer index keeps 0,1 + 0,2 style noise out of the labels.
            values[i] = Clean((Math.Round(first / step) + i) * step, step);
        }

        // Oś.
        return new PlotAxis(values, step);
    }

    /// <summary>The powers of ten covering <paramref name="min"/>..<paramref name="max"/> (both positive), at least one decade wide, for a logarithmic axis.</summary>
    // Podziałka w dekadach (oś logarytmiczna).
    public static PlotAxis Decades(double min, double max)
    {
        // Granice niedodatnie albo nieskończone…
        if (!double.IsFinite(min) || !double.IsFinite(max) || min <= 0 || max <= 0)
        {
            // …błąd programu.
            throw new ArgumentException("A logarithmic axis needs positive finite limits.");
        }

        // Odwrócone…
        if (max < min)
        {
            // …zamieniamy.
            (min, max) = (max, min);
        }

        // Dolna dekada.
        int low = (int)Math.Floor(Math.Log10(min) + 1e-9);
        // Górna.
        int high = (int)Math.Ceiling(Math.Log10(max) - 1e-9);
        // Ta sama…
        if (high <= low)
        {
            // …o jedną więcej.
            high = low + 1;
        }

        // Wartości 10^k.
        double[] values = [.. Enumerable.Range(low, high - low + 1).Select(power => double.Parse("1e" + power.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))];
        // Oś.
        return new PlotAxis(values, values[0], Logarithmic: true);
    }

    /// <summary>The value as an axis label: a comma, no trailing zeros, no "-0" and a real minus sign.</summary>
    // Napis wartości (polski przecinek, minus).
    public static string Label(double value, double step)
    {
        // Liczba miejsc.
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 0, 10);
        // Tekst.
        string text = Math.Abs(Clean(value, step)).ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture).Replace('.', ',');
        // Minus.
        return value < 0 && text != "0" ? "−" + text : text;
    }

    // Ładny krok (1, 2, 5 razy potęga 10).
    private static double NiceStep(double raw)
    {
        // Rząd wielkości.
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        // Ułamek.
        double fraction = raw / magnitude;
        // Ładny.
        double nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10;
        // Krok.
        return nice * magnitude;
    }

    // Zaokrągla szum.
    private static double Clean(double value, double step)
    {
        // Liczba miejsc.
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9) + 1, 0, 12);
        // Zaokrąglona.
        double rounded = Math.Round(value, decimals);
        // Bez −0.
        return rounded == 0 ? 0 : rounded;
    }
}
