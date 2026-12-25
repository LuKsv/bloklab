// Biblioteki: niezmienne tablice, funkcje wymierne i pierwiastki.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>
/// The asymptotic Bode magnitude of a transfer without parameters. The transfer is written as
/// <c>G(s) = K · sᵐ · Π(1 + s/zᵢ) / Π(1 + s/pⱼ)</c> (pairs of complex roots as <c>s²/ωₙ² + 2ζs/ωₙ + 1</c>); then the asymptote is a straight
/// line of slope <c>20·m</c> dB/dec below the first corner, and every corner bends it by 20 dB/dec per first-order factor
/// (up for a zero, down for a pole) and by 40 dB/dec per second-order one.
/// </summary>
// Asymptoty wykresu Bodego: wzmocnienie, pierwiastki w zerze, człony i załamania.
public sealed class BodeAsymptotes
{
    // Tolerancja zera.
    private const double Axis = 1e-9;

    // Konstruktor prywatny.
    private BodeAsymptotes(RationalFunction transfer, BigRational gain, int originPower, ImmutableArray<BodeTerm> terms, ImmutableArray<BodeCorner> corners)
    {
        // Zapamiętujemy transmitancję.
        Transfer = transfer;
        // Zapamiętujemy wzmocnienie.
        Gain = gain;
        // Zapamiętujemy potęgę s w zerze.
        OriginPower = originPower;
        // Zapamiętujemy człony.
        Terms = terms;
        // Zapamiętujemy załamania.
        Corners = corners;
    }

    /// <summary>The transfer.</summary>
    // Transmitancja.
    public RationalFunction Transfer { get; }

    /// <summary>The gain <c>K</c> of the Bode form: the transfer without <c>sᵐ</c> at <c>s → 0</c> (it may be negative; the magnitude uses <c>|K|</c>).</summary>
    // Wzmocnienie K w postaci Bodego.
    public BigRational Gain { get; }

    /// <summary>The power <c>m</c> of <c>s</c> in front: zeros at the origin minus poles at the origin (−1 for an integrator).</summary>
    // Potęga s (zera minus bieguny w zerze).
    public int OriginPower { get; }

    /// <summary>The elementary factors, by corner frequency (zeros before poles at the same frequency).</summary>
    // Człony elementarne.
    public ImmutableArray<BodeTerm> Terms { get; }

    /// <summary>The corners in increasing order of frequency (equal frequencies are merged).</summary>
    // Załamania asymptoty.
    public ImmutableArray<BodeCorner> Corners { get; }

    /// <summary>The slope of the asymptote below the first corner, in units of 20 dB per decade (equal to <see cref="OriginPower"/>).</summary>
    // Nachylenie początkowe (×20 dB/dek).
    public int InitialSlope => OriginPower;

    /// <summary>The slope above the last corner, in units of 20 dB per decade (the degree of the numerator minus the degree of the denominator).</summary>
    // Nachylenie końcowe.
    public int FinalSlope => Corners.IsEmpty ? OriginPower : Corners[^1].SlopeAfter;

    /// <summary>The asymptote at <c>ω = 1</c> if no corner were below it: <c>20·log₁₀|K|</c> (the starting height of the first segment at ω = 1).</summary>
    // Wzmocnienie w dB.
    public double GainDb => 20 * Math.Log10(Math.Abs(Gain.ToDouble()));

    /// <summary>Builds the Bode form of a transfer.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    // Liczy asymptoty.
    public static BodeAsymptotes Of(RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Bez parametrów.
        if (transfer.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Komunikat.
            throw new ArgumentException("Charakterystyki asymptotyczne liczymy tylko dla transmitancji bez parametrów.", nameof(transfer));
        }

        // Zero nie ma charakterystyki.
        if (transfer.IsZero)
        {
            // Komunikat.
            throw new ArgumentException("Transmitancja równa zero nie ma charakterystyki asymptotycznej.", nameof(transfer));
        }

        // Licznik bez czynników s i ich liczba.
        (UnivariatePolynomial numerator, int zerosAtOrigin) = WithoutOrigin(UnivariatePolynomial.FromPolynomial(transfer.Numerator, Symbol.S));
        // Mianownik bez czynników s i ich liczba.
        (UnivariatePolynomial denominator, int polesAtOrigin) = WithoutOrigin(UnivariatePolynomial.FromPolynomial(transfer.Denominator, Symbol.S));
        // Wzmocnienie: iloraz najniższych współczynników.
        BigRational gain = LowestCoefficient(numerator) / LowestCoefficient(denominator);
        // Człony licznika i mianownika.
        List<BodeTerm> terms = [.. Factors(numerator, inNumerator: true), .. Factors(denominator, inNumerator: false)];
        // Sortujemy po częstotliwości (zera przed biegunami).
        terms.Sort((a, b) =>
        {
            int byFrequency = a.Frequency.CompareTo(b.Frequency);
            return byFrequency != 0 ? byFrequency : b.InNumerator.CompareTo(a.InNumerator);
        });
        // Potęga s w zerze.
        int origin = zerosAtOrigin - polesAtOrigin;
        // Wzmocnienie w dB.
        double baseDb = 20 * Math.Log10(Math.Abs(gain.ToDouble()));
        // Załamania.
        List<BodeCorner> corners = [];
        // Bieżące nachylenie.
        int slope = origin;
        // Indeks członu.
        int index = 0;
        // Kolejne grupy członów o tej samej częstotliwości.
        while (index < terms.Count)
        {
            // Częstotliwość.
            double frequency = terms[index].Frequency;
            // Człony w tym punkcie.
            List<BodeTerm> here = [];
            // Zbieramy człony o tej częstotliwości.
            while (index < terms.Count && Same(terms[index].Frequency, frequency))
            {
                // Dodajemy człon.
                here.Add(terms[index++]);
            }

            // The asymptote at this corner: the starting line plus the bends of the corners below.
            double value = baseDb + (20 * origin * Math.Log10(frequency)) + corners.Sum(corner => 20 * (corner.SlopeAfter - corner.SlopeBefore) * Math.Log10(frequency / corner.Frequency));
            // Nachylenie po załamaniu.
            int after = slope + here.Sum(term => term.SlopeChange);
            // Załamanie.
            corners.Add(new BodeCorner(frequency, [.. here], slope, after, value));
            // Nowe nachylenie.
            slope = after;
        }

        // Gotowe asymptoty.
        return new BodeAsymptotes(transfer, gain, origin, [.. terms], [.. corners]);
    }

    /// <summary>The value of the asymptote at <paramref name="omega"/> in dB.</summary>
    /// <param name="omega">The frequency in rad/s, positive.</param>
    // Wartość asymptoty w dB dla pulsacji.
    public double MagnitudeDbAt(double omega)
    {
        // Pulsacja dodatnia.
        if (!(omega > 0))
        {
            // Błąd.
            throw new ArgumentOutOfRangeException(nameof(omega), "Pulsacja ma być dodatnia.");
        }

        // Prosta początkowa.
        double value = GainDb + (20 * OriginPower * Math.Log10(omega));
        // Każde załamanie przed pulsacją.
        foreach (BodeCorner corner in Corners.TakeWhile(corner => corner.Frequency < omega))
        {
            // Zmiana nachylenia.
            value += 20 * (corner.SlopeAfter - corner.SlopeBefore) * Math.Log10(omega / corner.Frequency);
        }

        // Wartość.
        return value;
    }

    /// <summary>Whether two corner frequencies are the same up to rounding of the root finder.</summary>
    // Czy dwie częstotliwości są równe.
    private static bool Same(double a, double b) => Math.Abs(a - b) <= 1e-7 * Math.Max(a, b);

    // The polynomial divided by the highest power of s that divides it, and that power.
    private static (UnivariatePolynomial Reduced, int Power) WithoutOrigin(UnivariatePolynomial polynomial)
    {
        // Coefficients are listed from the highest power; trailing zeros are the factors s.
        int power = 0;
        // Liczymy zera na końcu współczynników.
        for (int i = polynomial.Coefficients.Length - 1; i >= 0 && polynomial.Coefficients[i].IsZero; i--)
        {
            // Jeszcze jeden czynnik s.
            power++;
        }

        // Wielomian bez tych czynników i ich liczba.
        return (UnivariatePolynomial.FromCoefficients(polynomial.Coefficients.Take(polynomial.Coefficients.Length - power)), power);
    }

    // Wyraz wolny.
    private static BigRational LowestCoefficient(UnivariatePolynomial polynomial) => polynomial.Coefficients[^1];

    // First-order terms from the real roots and second-order terms from the pairs of complex ones.
    private static IEnumerable<BodeTerm> Factors(UnivariatePolynomial polynomial, bool inNumerator)
    {
        // Stała nie daje członów.
        if (polynomial.Degree < 1)
        {
            // Koniec.
            yield break;
        }

        // Każdy pierwiastek.
        foreach (PolynomialRoot root in RootFinder.Roots(polynomial))
        {
            // Skala.
            double scale = Math.Max(1, root.Value.Magnitude);
            // Rzeczywisty.
            if (Math.Abs(root.Value.Imaginary) <= 1e-9 * scale)
            {
                // Część rzeczywista.
                double real = root.Value.Real;
                // Człon pierwszego rzędu.
                yield return new BodeTerm(BodeTermKind.FirstOrder, Math.Abs(real), inNumerator, root.Multiplicity, null, real > 0);
            }
            // Zespolony z dodatnią częścią urojoną.
            else if (root.Value.Imaginary > 0)
            {
                // One term per pair: the root with a positive imaginary part stands for both.
                double natural = root.Value.Magnitude;
                // Człon drugiego rzędu z tłumieniem.
                yield return new BodeTerm(BodeTermKind.SecondOrder, natural, inNumerator, root.Multiplicity, -root.Value.Real / natural, root.Value.Real > 0);
            }
        }
    }
}
