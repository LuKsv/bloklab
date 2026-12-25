// Biblioteki: niezmienne tablice, Complex, funkcje wymierne, pierwiastki i numeryka.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Numeric;

// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>
/// The Nyquist plot of an open loop <c>G</c> without parameters and the Nyquist criterion for the unity-feedback loop:
/// the number of clockwise encirclements <c>N</c> of the point −1 by <c>G(s)</c> along the contour (the imaginary axis from −j∞ to +j∞,
/// closed on the right; poles on the axis are bypassed by small semicircles into the right half-plane), the number <c>P</c> of open-loop poles
/// in the right half-plane, and <c>Z = N + P</c>, the number of closed-loop poles there. The loop is stable when <c>Z = 0</c>.
/// </summary>
// Wykres Nyquista i liczba okrążeń punktu −1.
public sealed record NyquistPlot
{
    // Gęstość punktów.
    private const int PointsPerDecade = 120;

    // Konstruktor prywatny.
    private NyquistPlot(ImmutableArray<double> frequencies, ImmutableArray<Complex> curve, int encirclements, int openLoopRightPoles, bool onCriticalPoint, string? message)
    {
        // Zapamiętujemy pulsacje.
        Frequencies = frequencies;
        // Zapamiętujemy krzywą.
        Curve = curve;
        // Zapamiętujemy okrążenia.
        ClockwiseEncirclements = encirclements;
        // Zapamiętujemy bieguny po prawej.
        OpenLoopRightPoles = openLoopRightPoles;
        // Zapamiętujemy przejście przez −1.
        PassesThroughMinusOne = onCriticalPoint;
        // Zapamiętujemy komunikat.
        Message = message;
    }

    /// <summary>The frequencies ω &gt; 0 of the drawn branch (the branch for ω &lt; 0 is its mirror image in the real axis).</summary>
    // Pulsacje.
    public ImmutableArray<double> Frequencies { get; }

    /// <summary>The values <c>G(jω)</c> at <see cref="Frequencies"/> (NaN where G is infinite).</summary>
    // Punkty G(jω).
    public ImmutableArray<Complex> Curve { get; }

    /// <summary>The number N of clockwise encirclements of −1 (negative: counterclockwise).</summary>
    // Okrążenia zgodnie z ruchem wskazówek.
    public int ClockwiseEncirclements { get; }

    /// <summary>The number P of poles of G in the open right half-plane.</summary>
    // Bieguny toru otwartego po prawej.
    public int OpenLoopRightPoles { get; }

    /// <summary>The number Z = N + P of closed-loop poles in the right half-plane (valid unless <see cref="PassesThroughMinusOne"/>).</summary>
    // Bieguny układu zamkniętego po prawej: Z = N + P.
    public int ClosedLoopRightPoles => ClockwiseEncirclements + OpenLoopRightPoles;

    /// <summary>Whether the curve passes through −1 (the loop is on the stability limit and the criterion gives no count).</summary>
    // Czy krzywa przechodzi przez −1.
    public bool PassesThroughMinusOne { get; }

    /// <summary>Whether the closed loop is asymptotically stable by the criterion (Z = 0 and the curve does not touch −1).</summary>
    // Czy układ zamknięty stabilny.
    public bool IsStable => Message is null && !PassesThroughMinusOne && ClosedLoopRightPoles == 0;

    /// <summary>A Polish reason why nothing was computed (an improper transfer), or null.</summary>
    // Komunikat.
    public string? Message { get; }

    /// <summary>Draws the curve and counts the encirclements.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    // Liczy wykres i okrążenia.
    public static NyquistPlot Of(RationalFunction openLoop)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(openLoop);
        // Bez parametrów.
        if (openLoop.Variables.Any(symbol => symbol != Symbol.S))
        {
            // Komunikat.
            throw new ArgumentException("Wykres Nyquista rysujemy tylko dla transmitancji bez parametrów.", nameof(openLoop));
        }

        // Zero.
        if (openLoop.IsZero)
        {
            // Komunikat.
            throw new ArgumentException("Transmitancja równa zero nie ma wykresu Nyquista.", nameof(openLoop));
        }

        // Licznik.
        UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(openLoop.Numerator, Symbol.S);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(openLoop.Denominator, Symbol.S);
        // Transmitancja niewłaściwa.
        if (numerator.Degree > denominator.Degree)
        {
            // Komunikat.
            return new NyquistPlot([], [], 0, 0, false, "Transmitancja jest niewłaściwa (stopień licznika większy od stopnia mianownika): wykres Nyquista nie zamyka się na nieskończoności.");
        }

        // Bieguny.
        Complex[] poles = denominator.Degree < 1 ? [] : [.. RootFinder.Roots(denominator).SelectMany(r => Enumerable.Repeat(r.Value, r.Multiplicity))];
        // Po prawej.
        int rightPoles = poles.Count(p => p.Real > 1e-9 * Math.Max(1, p.Magnitude));
        // Na osi urojonej.
        double[] axisPoles = [.. poles.Where(p => Math.Abs(p.Real) <= 1e-9 * Math.Max(1, p.Magnitude)).Select(p => p.Imaginary)];

        // Zakres pulsacji.
        (double low, double high) = FrequencyResponse.Range(openLoop);
        // Szerzej w dół.
        low /= 100;
        // Szerzej w górę.
        high *= 100;
        // Siatka pulsacji.
        double[] positive = Grid(low, high);
        // Krzywa.
        Complex[] curve = [.. positive.Select(w => Value(numerator, denominator, new Complex(0, w)))];

        // Okrążenia i przejście przez −1.
        (int turns, bool onPoint) = Winding(numerator, denominator, positive, axisPoles);
        // Wykres.
        return new NyquistPlot([.. positive], [.. curve], -turns, rightPoles, onPoint, null);
    }

    // Siatka logarytmiczna.
    private static double[] Grid(double low, double high)
    {
        // Liczba punktów.
        int count = (int)Math.Ceiling(Math.Log10(high / low) * PointsPerDecade) + 1;
        // Pulsacje.
        return [.. Enumerable.Range(0, count).Select(i => low * Math.Pow(high / low, (double)i / (count - 1)))];
    }

    // G(s).
    private static Complex Value(UnivariatePolynomial numerator, UnivariatePolynomial denominator, Complex s) =>
        numerator.Evaluate(s) / denominator.Evaluate(s);

    // The smallest distance of G(jω) from −1 for ω > 0, refined around the closest grid point (the curve may pass between two samples).
    private static double ClosestApproach(UnivariatePolynomial numerator, UnivariatePolynomial denominator, double[] positive)
    {
        // Odległość od −1.
        double Distance(double w) => (Value(numerator, denominator, new Complex(0, w)) + 1).Magnitude;
        // Najbliższy punkt siatki.
        int best = 0;
        // Każdy punkt.
        for (int i = 1; i < positive.Length; i++)
        {
            // Bliżej.
            if (Distance(positive[i]) < Distance(positive[best]))
            {
                // Zapamiętujemy.
                best = i;
            }
        }

        // Lewa granica szukania.
        double low = Math.Log(positive[Math.Max(0, best - 1)]);
        // Prawa granica.
        double high = Math.Log(positive[Math.Min(positive.Length - 1, best + 1)]);
        // Szukanie trójdzielne.
        for (int step = 0; step < 100; step++)
        {
            // Punkt 1/3.
            double a = low + ((high - low) / 3);
            // Punkt 2/3.
            double b = high - ((high - low) / 3);
            // Minimum po lewej.
            if (Distance(Math.Exp(a)) < Distance(Math.Exp(b)))
            {
                // Zawężamy z prawej.
                high = b;
            }
            // Minimum po prawej.
            else
            {
                // Zawężamy z lewej.
                low = a;
            }
        }

        // Najmniejsza odległość.
        return Distance(Math.Exp((low + high) / 2));
    }

    // The counterclockwise turns of G(s) + 1 around 0 along the whole contour, and whether the curve comes very close to 0.
    private static (int Turns, bool OnPoint) Winding(UnivariatePolynomial numerator, UnivariatePolynomial denominator, double[] positive, double[] axisPoles)
    {
        // Punkty konturu.
        List<Complex> path = [];
        // Bieguny na osi (i zero) do obejścia.
        double[] centres = [.. axisPoles.Concat([0.0]).Distinct()];
        // Wszystkie pulsacje od −∞ do ∞.
        double[] all = [.. positive.Reverse().Select(w => -w).Concat(positive).Concat(centres).Order()];
        // Promień półokręgów.
        double radius = 1e-4;
        // Indeks.
        int i = 0;
        // The point of the contour at the frequency w, or semicircles into the right half-plane around the poles on the axis.
        void Add(Complex s) => path.Add(Value(numerator, denominator, s));
        // Przez wszystkie pulsacje.
        while (i < all.Length)
        {
            // Pulsacja.
            double w = all[i];
            // Biegun w pobliżu.
            double? pole = centres.Where(p => Math.Abs(w - p) < Math.Max(radius, 0.03 * Math.Abs(p))).Cast<double?>().FirstOrDefault();
            // Brak bieguna.
            if (pole is null)
            {
                // Zwykły punkt.
                Add(new Complex(0, w));
                // Dalej.
                i++;
                // Następny.
                continue;
            }

            // Approach: points closing in on the pole, the semicircle (θ from −90° to 90°), then points leaving it.
            double p = pole.Value;
            // Zasięg obejścia.
            double reach = Math.Max(radius, 0.03 * Math.Abs(p));
            // Zbliżanie.
            for (int k = 8; k >= 0; k--)
            {
                // Punkt przed biegunem.
                Add(new Complex(0, p - radius - (radius * Math.Pow(2, k) * (reach / radius) / 256)));
            }

            // Półokrąg.
            for (int step = 0; step <= 120; step++)
            {
                // Kąt.
                double theta = (-Math.PI / 2) + (Math.PI * step / 120);
                // Punkt półokręgu.
                Add(new Complex(radius * Math.Cos(theta), p + (radius * Math.Sin(theta))));
            }

            // Oddalanie.
            for (int k = 0; k <= 8; k++)
            {
                // Punkt za biegunem.
                Add(new Complex(0, p + radius + (radius * Math.Pow(2, k) * (reach / radius) / 256)));
            }

            // Pomijamy siatkę w obejściu.
            while (i < all.Length && all[i] < p + reach)
            {
                // Dalej.
                i++;
            }
        }

        // Suma kątów.
        double total = 0;
        // Najmniejsza odległość od −1.
        double nearest = double.PositiveInfinity;
        // Poprzedni punkt G + 1.
        Complex previous = path[0] + 1;
        // Każdy kolejny.
        foreach (Complex point in path.Skip(1))
        {
            // Punkt G + 1.
            Complex current = point + 1;
            // Odległość.
            nearest = Math.Min(nearest, current.Magnitude);
            // Kąt między punktami.
            total += Math.Atan2((previous.Real * current.Imaginary) - (previous.Imaginary * current.Real), (previous.Real * current.Real) + (previous.Imaginary * current.Imaginary));
            // Następny.
            previous = current;
        }

        // Okrążenia i przejście przez −1.
        return ((int)Math.Round(total / (2 * Math.PI)), nearest < 1e-4 || ClosestApproach(numerator, denominator, positive) < 1e-6);
    }
}
