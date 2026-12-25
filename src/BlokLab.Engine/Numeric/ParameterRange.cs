// Biblioteka formatowania liczb.
using System.Globalization;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>Range and step of a slider for a numeric parameter, chosen from its current value (1, 2, 5 × 10ⁿ).</summary>
// Zakres suwaka parametru: od, do i krok.
public sealed record ParameterRange(double Min, double Max, double Step)
{
    /// <summary>The range for <paramref name="value"/>: from 0 to about twice the value (a negative value mirrors it; 0 gives −1…1).</summary>
    // Dobiera zakres suwaka do wartości parametru.
    public static ParameterRange For(double value)
    {
        // Wartość musi być skończona.
        if (!double.IsFinite(value))
        {
            // Błąd programu.
            throw new ArgumentException("A slider needs a finite value.", nameof(value));
        }

        // Dla zera zakres symetryczny.
        if (value == 0)
        {
            // Od −1 do 1 co 0,01.
            return new ParameterRange(-1, 1, 0.01);
        }

        // Górna granica: ładna liczba co najmniej 2·|wartość|.
        double top = NiceAtLeast(2 * Math.Abs(value));
        // Krok: około setnej części zakresu.
        double step = NiceAtMost(top / 100);
        // Zakres po stronie znaku wartości.
        return value > 0 ? new ParameterRange(0, top, step) : new ParameterRange(-top, 0, step);
    }

    /// <summary>Whether <paramref name="value"/> is inside the range.</summary>
    // Czy wartość mieści się w zakresie (z małym marginesem).
    public bool Contains(double value) => value >= Min - 1e-12 && value <= Max + 1e-12;

    /// <summary>The value as text for a parameter: rounded to the step, a dot, no trailing zeros.</summary>
    // Wartość jako tekst z tyloma miejscami po przecinku, ile ma krok.
    public string Text(double value)
    {
        // Liczba miejsc po przecinku z kroku.
        int decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(Step) - 1e-9), 0, 10);
        // Zaokrąglenie i zapis bez zbędnych zer.
        return Math.Round(value, decimals, MidpointRounding.AwayFromZero).ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture);
    }

    // Najmniejsza ładna liczba (1, 2, 5 razy potęga 10) nie mniejsza od x.
    private static double NiceAtLeast(double x)
    {
        // Potęga dziesiątki.
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(x)));
        // Część x w tej potędze.
        double fraction = x / magnitude;
        // Zaokrąglenie w górę do 1, 2, 5 albo 10.
        return (fraction <= 1 + 1e-9 ? 1 : fraction <= 2 + 1e-9 ? 2 : fraction <= 5 + 1e-9 ? 5 : 10) * magnitude;
    }

    // Największa ładna liczba nie większa od x.
    private static double NiceAtMost(double x)
    {
        // Potęga dziesiątki.
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(x)));
        // Część x w tej potędze.
        double fraction = x / magnitude;
        // Zaokrąglenie w dół do 5, 2 albo 1.
        return (fraction >= 5 - 1e-9 ? 5 : fraction >= 2 - 1e-9 ? 2 : 1) * magnitude;
    }
}
