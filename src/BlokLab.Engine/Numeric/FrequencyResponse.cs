// Biblioteki: niezmienne tablice, Complex, funkcje wymierne i pierwiastki wielomianów.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The frequency response <c>G(jω)</c> of a transfer without parameters on a logarithmic grid of <c>ω</c>: the magnitude in decibels
/// (<c>20·log₁₀|G|</c>) and the phase in degrees, continuous (unwrapped). The grid covers the poles and zeros with one decade of margin.
/// The phase is the sum of the angles of the factors, so a pole at the origin gives −90° each and no jump of 360° appears.
/// </summary>
// Charakterystyka częstotliwościowa (Bodego): moduł w dB i faza w stopniach dla kolejnych pulsacji.
public sealed record FrequencyResponse
{
    /// <summary>Samples per decade of <c>ω</c> unless another number is asked for.</summary>
    // Domyślna liczba punktów na dekadę.
    public const int DefaultPointsPerDecade = 50;

    // Pierwiastki bliżej zera niż ta wartość nie wyznaczają zakresu pulsacji.
    private const double Axis = 1e-9;

    // Konstruktor prywatny: obiekty tylko z metod Of.
    private FrequencyResponse(ImmutableArray<double> frequencies, ImmutableArray<double> magnitudeDb, ImmutableArray<double> phaseDegrees, string? message)
    {
        // Zapamiętujemy pulsacje.
        Frequencies = frequencies;
        // Zapamiętujemy moduł w dB.
        MagnitudeDb = magnitudeDb;
        // Zapamiętujemy fazę.
        PhaseDegrees = phaseDegrees;
        // Zapamiętujemy komunikat.
        Message = message;
    }

    /// <summary>The angular frequencies in rad/s, increasing (empty when there is a <see cref="Message"/>).</summary>
    // Pulsacje ω (rosnąco, skala logarytmiczna).
    public ImmutableArray<double> Frequencies { get; }

    /// <summary>The magnitude in dB at <see cref="Frequencies"/>; NaN where <c>G(jω)</c> is infinite (a pole on the imaginary axis).</summary>
    // Moduł 20·log|G(jω)| w dB.
    public ImmutableArray<double> MagnitudeDb { get; }

    /// <summary>The unwrapped phase in degrees at <see cref="Frequencies"/>; NaN where the magnitude is.</summary>
    // Faza G(jω) w stopniach (ciągła).
    public ImmutableArray<double> PhaseDegrees { get; }

    /// <summary>A Polish reason why nothing was computed, or null.</summary>
    // Komunikat, gdy charakterystyki nie da się policzyć.
    public string? Message { get; }

    /// <summary>The response on the grid chosen from the poles and zeros.</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>.</exception>
    // Charakterystyka w zakresie dobranym do biegunów i zer.
    public static FrequencyResponse Of(RationalFunction transfer, int pointsPerDecade = DefaultPointsPerDecade)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // Zero nie ma charakterystyki.
        if (transfer.IsZero)
        {
            // Komunikat dla transmitancji zerowej.
            return Nothing("Transmitancja jest równa zero: charakterystyka częstotliwościowa nie istnieje (moduł to −∞ dB).");
        }

        // Zakres pulsacji z biegunów i zer.
        (double from, double to) = Range(transfer);
        // Liczymy w tym zakresie.
        return Of(transfer, from, to, pointsPerDecade);
    }

    /// <summary>The response for <c>ω</c> from <paramref name="from"/> to <paramref name="to"/> (both positive, <c>from &lt; to</c>).</summary>
    /// <exception cref="ArgumentException">The transfer contains a symbol other than <c>s</c>, or the range or the number of points is wrong.</exception>
    // Charakterystyka w podanym zakresie pulsacji.
    public static FrequencyResponse Of(RationalFunction transfer, double from, double to, int pointsPerDecade = DefaultPointsPerDecade)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // Zakres musi być dodatni i rosnący.
        if (!(from > 0) || !(to > from) || !double.IsFinite(to))
        {
            // Błąd zakresu.
            throw new ArgumentException("Zakres pulsacji ma być dodatni i rosnący (od < do).", nameof(from));
        }

        // Rozsądna liczba punktów na dekadę.
        if (pointsPerDecade is < 2 or > 1000)
        {
            // Błąd liczby punktów.
            throw new ArgumentOutOfRangeException(nameof(pointsPerDecade), "Liczba punktów na dekadę: od 2 do 1000.");
        }

        // Zero nie ma charakterystyki.
        if (transfer.IsZero)
        {
            // Komunikat dla transmitancji zerowej.
            return Nothing("Transmitancja jest równa zero: charakterystyka częstotliwościowa nie istnieje (moduł to −∞ dB).");
        }

        // Licznik jako wielomian s.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        // Mianownik jako wielomian s.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        // Zera transmitancji.
        Complex[] zeros = Roots(numerator);
        // Bieguny transmitancji.
        Complex[] poles = Roots(denominator);
        // Znak wzmocnienia (iloraz współczynników wiodących).
        double gain = (numerator.LeadingCoefficient / denominator.LeadingCoefficient).ToDouble();
        // Liczba punktów: dekady razy punkty na dekadę.
        int count = Math.Max(2, (int)Math.Round(Math.Log10(to / from) * pointsPerDecade) + 1);
        // Tablica pulsacji.
        double[] omega = new double[count];
        // Tablica modułu.
        double[] magnitude = new double[count];
        // Tablica fazy.
        double[] phase = new double[count];
        // Skala współczynników do rozpoznania zera.
        double scale = ReferenceScale(numerator, denominator);
        // Dla każdego punktu.
        for (int i = 0; i < count; i++)
        {
            // Pulsacja w skali logarytmicznej.
            omega[i] = from * Math.Pow(to / from, (double)i / (count - 1));
            // s = jω.
            Complex s = new(0, omega[i]);
            // Licznik w jω.
            Complex top = numerator.Evaluate(s);
            // Mianownik w jω.
            Complex bottom = denominator.Evaluate(s);
            // Wartość nieskończona albo zero: punktu nie rysujemy.
            if (bottom.Magnitude < 1e-12 * scale || top.Magnitude < 1e-12 * scale)
            {
                // G(jω) is infinite (a pole on the axis) or zero (a zero on the axis) exactly here.
                magnitude[i] = double.NaN;
                // Faza też nieokreślona.
                phase[i] = double.NaN;
                // Dalej.
                continue;
            }

            // Moduł w dB.
            magnitude[i] = 20 * Math.Log10(top.Magnitude / bottom.Magnitude);
            // Ujemne wzmocnienie dodaje 180°.
            double angle = gain < 0 ? Math.PI : 0;
            // Faza: suma kątów zer minus suma kątów biegunów (ciągła, bez skoków o 360°).
            angle += zeros.Sum(zero => Angle(zero, omega[i])) - poles.Sum(pole => Angle(pole, omega[i]));
            // Radiany na stopnie.
            phase[i] = angle * 180 / Math.PI;
        }

        // Gotowa charakterystyka.
        return new FrequencyResponse([.. omega], [.. magnitude], [.. phase], null);
    }

    /// <summary>The magnitude in dB of <c>G(jω)</c> at one frequency, or NaN where it is infinite or zero.</summary>
    // Moduł w dB w jednej pulsacji.
    public static double MagnitudeDbAt(RationalFunction transfer, double omega)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // G(jω).
        Complex value = At(transfer, omega);
        // Moduł w dB (nieskończoność dla zera albo bieguna).
        return double.IsFinite(value.Magnitude) && value.Magnitude > 0 ? 20 * Math.Log10(value.Magnitude) : double.NaN;
    }

    /// <summary>The continuous (unwrapped) phase of <c>G(jω)</c> at one frequency in degrees, as in <see cref="PhaseDegrees"/>; it does not depend on the grid.</summary>
    /// <param name="transfer">A transfer without parameters, not zero.</param>
    /// <param name="omega">The frequency in rad/s, positive.</param>
    // Faza w stopniach w jednej pulsacji (ciągła jak na wykresie).
    public static double PhaseDegreesAt(RationalFunction transfer, double omega)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // Faza wymaga transmitancji różnej od zera i ω > 0.
        if (transfer.IsZero || !(omega > 0))
        {
            // Błąd argumentów.
            throw new ArgumentException("Faza istnieje dla transmitancji różnej od zera i dodatniej pulsacji.", nameof(omega));
        }

        // Licznik.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        // Znak wzmocnienia.
        double gain = (numerator.LeadingCoefficient / denominator.LeadingCoefficient).ToDouble();
        // Ujemne wzmocnienie dodaje 180°.
        double angle = gain < 0 ? Math.PI : 0;
        // Kąty zer minus kąty biegunów.
        angle += Roots(numerator).Sum(zero => Angle(zero, omega)) - Roots(denominator).Sum(pole => Angle(pole, omega));
        // Radiany na stopnie.
        return angle * 180 / Math.PI;
    }

    /// <summary>The value of <c>G(jω)</c> at one frequency (infinite or NaN components when the denominator vanishes).</summary>
    // Wartość G(jω).
    public static Complex At(RationalFunction transfer, double omega)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // Licznik.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S);
        // s = jω.
        Complex s = new(0, omega);
        // Iloraz licznika i mianownika.
        return numerator.Evaluate(s) / denominator.Evaluate(s);
    }

    /// <summary>The range of <c>ω</c> of the default grid: from a decade below the smallest pole or zero to a decade above the largest (0,01 … 100 without any).</summary>
    // Zakres pulsacji: dekadę przed najmniejszym i dekadę za największym modułem pierwiastka.
    public static (double From, double To) Range(RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Tylko transmitancja bez parametrów.
        RequireNumeric(transfer);
        // Moduły zer i biegunów (bez leżących w zerze).
        double[] magnitudes =
        [
            .. Roots(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S)).Concat(Roots(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S)))
                .Select(root => root.Magnitude).Where(m => m > Axis),
        ];
        // Bez takich pierwiastków: zakres domyślny.
        if (magnitudes.Length == 0)
        {
            // Od 0,01 do 100.
            return (0.01, 100);
        }

        // Dolna dekada.
        double low = Math.Floor(Math.Log10(magnitudes.Min())) - 1;
        // Górna dekada.
        double high = Math.Ceiling(Math.Log10(magnitudes.Max())) + 1;
        // Zakres co najmniej dwie dekady.
        return (Math.Pow(10, low), Math.Pow(10, Math.Max(high, low + 2)));
    }

    // The angle of (jω − root) as ω grows: continuous for a root off the imaginary axis, 90° for a root at the origin.
    private static double Angle(Complex root, double omega) => Math.Atan2(omega - root.Imaginary, -root.Real);

    // Pierwiastki wielomianu powtórzone według krotności.
    private static Complex[] Roots(UnivariatePolynomial polynomial) =>
        polynomial.Degree < 1 ? [] : [.. RootFinder.Roots(polynomial).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];

    // The size of the coefficients, to tell a vanishing value from a small one.
    private static double ReferenceScale(UnivariatePolynomial numerator, UnivariatePolynomial denominator) =>
        Math.Max(1, numerator.Coefficients.Concat(denominator.Coefficients).Max(c => Math.Abs(c.ToDouble())));

    // Sprawdza, że transmitancja nie ma parametrów.
    private static void RequireNumeric(RationalFunction transfer)
    {
        // Każda zmienna inna niż s to parametr.
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Błąd: parametry trzeba najpierw podstawić.
            throw new ArgumentException("Charakterystykę częstotliwościową liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }
    }

    // Pusta charakterystyka z komunikatem.
    private static FrequencyResponse Nothing(string message) => new([], [], [], message);
}
