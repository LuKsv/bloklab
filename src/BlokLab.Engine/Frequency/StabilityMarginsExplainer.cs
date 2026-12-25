// Biblioteki: formatowanie liczb, funkcje wymierne, wzory, kryteria i rozwiązania.
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>
/// Explains the stability margins of an open loop in a unity-feedback system: the gain crossover and the phase margin, the phase crossover and the
/// gain margin, and the Nyquist criterion. The Nyquist count of closed-loop poles in the right half-plane is checked against the Routh table of
/// the closed-loop polynomial.
/// </summary>
// Tłumaczy zapasy stabilności i kryterium Nyquista.
public static class StabilityMarginsExplainer
{
    /// <summary>The solution for an open loop without parameters.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    // Rozwiązanie.
    public static Solution Explain(RationalFunction openLoop)
    {
        // Zapasy.
        StabilityMargins margins = StabilityMargins.Of(openLoop);
        // Nyquist.
        NyquistPlot nyquist = NyquistPlot.Of(openLoop);
        // Wielomian charakterystyczny układu zamkniętego.
        CharacteristicInput closed = CharacteristicPolynomial.FromPolynomial(openLoop.Numerator + openLoop.Denominator);
        // Kroki.
        List<SolutionStep> steps = [];
        // Ostrzeżenia.
        List<string> warnings = [];

        // Krok: tor otwarty i zamknięty.
        steps.Add(new SolutionStep(steps.Count + 1, "Tor otwarty i układ zamknięty", "margins.loop",
            new RichTextBuilder().AddText("Zapasy stabilności czytamy z charakterystyk toru otwartego G(s) w układzie ze sprzężeniem jednostkowym. Wielomian charakterystyczny układu zamkniętego to licznik plus mianownik G.").Build(),
            [MathNode.EquationOf(new MathNode.Symbol("G"), DisplayBuilder.FromRational(openLoop)),
                .. closed.Polynomial is { } polynomial ? [MathNode.EquationOf(new MathNode.Text("M(s)"), DisplayBuilder.FromPolynomial(polynomial.Polynomial))] : Array.Empty<MathNode>()]));

        // Krok: zapas fazy.
        steps.Add(new SolutionStep(steps.Count + 1, "Pulsacja odcięcia i zapas fazy", "margins.phase",
            new RichTextBuilder().AddText(margins.GainCrossovers.IsEmpty
                ? "Moduł |G(jω)| nigdy nie przecina 0 dB, więc nie ma pulsacji odcięcia ani zapasu fazy."
                : "Pulsacja odcięcia ωc to częstotliwość, przy której |G(jωc)| = 1 (0 dB). Zapas fazy to PM = 180° + arg G(jωc).").Build(),
            margins.GainCrossovers.Select(c => (MathNode)new MathNode.Text($"ωc = {Number(c.Frequency)} rad/s,  PM = {Number(c.PhaseMarginDegrees)}°"))));

        // Krok: zapas modułu.
        steps.Add(new SolutionStep(steps.Count + 1, "Pulsacja przecięcia fazy i zapas modułu", "margins.gain",
            new RichTextBuilder().AddText(margins.PhaseCrossovers.IsEmpty
                ? "Faza nie przechodzi przez −180°, więc nie ma zapasu modułu: wzmocnienie można zwiększać bez końca."
                : "Pulsacja ωπ to częstotliwość, przy której arg G(jωπ) = −180°. Zapas modułu to GM = 1/|G(jωπ)|, czyli −20·lg|G(jωπ)| dB.").Build(),
            margins.PhaseCrossovers.Select(c => (MathNode)new MathNode.Text($"ωπ = {Number(c.Frequency)} rad/s,  GM = {Number(c.GainMargin)} = {Number(c.GainMarginDb)} dB"))));

        // Bieguny po prawej z Routha.
        int? routh = null;
        // Werdykt Routha.
        if (closed.Polynomial is { } characteristic && RouthCriterion.Judge(characteristic) is { } verdict)
        {
            // Liczba biegunów po prawej.
            routh = verdict.RightHalfPlaneRoots;
        }

        // Metody sprawdzenia.
        List<string> verified = [];
        // Wniosek.
        string conclusion;
        // Nyquist się nie udał.
        if (nyquist.Message is not null)
        {
            // Komunikat.
            conclusion = nyquist.Message;
        }
        // Przez −1.
        else if (nyquist.PassesThroughMinusOne)
        {
            // Wniosek: granica stabilności.
            conclusion = "Krzywa Nyquista przechodzi przez punkt −1: układ zamknięty jest na granicy stabilności (zapas modułu 0 dB lub zapas fazy 0°).";
        }
        // Zwykły przypadek.
        else
        {
            // Wniosek z okrążeń.
            conclusion = $"N = {nyquist.ClockwiseEncirclements} okrążeń punktu −1 zgodnie z ruchem wskazówek, P = {nyquist.OpenLoopRightPoles} biegunów G w prawej półpłaszczyźnie, więc Z = N + P = {nyquist.ClosedLoopRightPoles}: układ zamknięty jest {(nyquist.IsStable ? "stabilny" : "niestabilny")}.";
            // Zgodne z Routhem.
            if (routh == nyquist.ClosedLoopRightPoles)
            {
                // Zapisujemy metodę.
                verified.Add("kryterium Routha dla układu zamkniętego");
            }
            // Niezgodne.
            else if (routh is not null)
            {
                // Ostrzeżenie.
                warnings.Add("Kryterium Nyquista i tablica Routha dają różne liczby biegunów w prawej półpłaszczyźnie; sprawdź transmitancję.");
            }
        }

        // Krok: Nyquist.
        steps.Add(new SolutionStep(steps.Count + 1, "Kryterium Nyquista", "margins.nyquist",
            new RichTextBuilder().AddText(conclusion).Build()));

        // Kilka przecięć.
        if (margins.GainCrossovers.Length > 1 || margins.PhaseCrossovers.Length > 1)
        {
            // Ostrzeżenie.
            warnings.Add("Jest kilka przecięć: w wyniku podano zapasy dla najniższej pulsacji, ale stabilność rozstrzyga kryterium Nyquista.");
        }

        // Tabela wyników.
        MathNode result = new MathNode.Matrix(new ValueList<ValueList<MathNode>>(
        [
            new ValueList<MathNode>([new MathNode.Text("ωc [rad/s]"), new MathNode.Text("PM [°]"), new MathNode.Text("ωπ [rad/s]"), new MathNode.Text("GM [dB]")]),
            new ValueList<MathNode>([Cell(margins.GainCrossoverFrequency), Cell(margins.PhaseMarginDegrees), Cell(margins.PhaseCrossoverFrequency), Cell(margins.GainMarginDb)]),
        ]));
        // Rozwiązanie.
        return new Solution($"Zapasy stabilności dla {UnicodeFormatter.Format(DisplayBuilder.FromRational(openLoop))}", "Wykres Bodego i kryterium Nyquista", steps, result, warnings, verified);
    }

    // Komórka tabeli (— dla braku).
    private static MathNode Cell(double? value) => new MathNode.Text(value is double number ? Number(number) : "—");

    // Liczba do trzech miejsc po przecinku, z przecinkiem dziesiętnym.
    private static string Number(double value)
    {
        // Zaokrąglenie.
        double rounded = Math.Round(value, 3);
        // Zapis z przecinkiem.
        string text = Math.Abs(rounded).ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');
        // Minus.
        return rounded < 0 && text != "0" ? "−" + text : text;
    }
}
