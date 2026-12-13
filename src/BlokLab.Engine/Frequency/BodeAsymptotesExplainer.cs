using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Frequency;

/// <summary>
/// Explains the asymptotic Bode magnitude step by step: the Bode form of the transfer, the elementary terms, the corner frequencies
/// with the slopes, and the sum of the asymptotes (the value at every corner). The result is the table of corners; it is checked
/// against the exact <c>|G(jω)|</c> far below the first corner and far above the last one.
/// </summary>
public static class BodeAsymptotesExplainer
{
    private const double CheckToleranceDb = 0.05;

    /// <summary>The solution with steps for a transfer without parameters.</summary>
    /// <exception cref="ArgumentException">The transfer is zero or contains a symbol other than <c>s</c>.</exception>
    public static Solution Explain(RationalFunction transfer)
    {
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(transfer);
        List<SolutionStep> steps = [];

        steps.Add(new SolutionStep(steps.Count + 1, "Postać Bodego", "bode.form",
            new RichTextBuilder().AddText("Zapisujemy transmitancję tak, żeby w każdym czynniku wyraz wolny był równy 1: G(s) = K·sᵐ·Π(1 + s/zᵢ) / Π(1 + s/pⱼ). Wtedy każdy czynnik daje jeden prosty wkład do wykresu.").Build(),
            [MathNode.EquationOf(Function(), DisplayBuilder.FromRational(transfer), BodeForm(asymptotes))]));

        steps.Add(new SolutionStep(steps.Count + 1, "Człony elementarne", "bode.terms",
            new RichTextBuilder().AddText($"Wzmocnienie K = {Number(asymptotes.Gain.ToDouble())} ({Db(asymptotes.GainDb)} dB dla ω = 1). {OriginSentence(asymptotes.OriginPower)} Każdy pierwiastek mianownika (biegun) obniża nachylenie, każdy pierwiastek licznika (zero) je podnosi.").Build(),
            asymptotes.Terms.Select(term => (MathNode)new MathNode.Text(TermText(term)))));

        steps.Add(new SolutionStep(steps.Count + 1, "Częstotliwości załamania i nachylenia", "bode.corners",
            new RichTextBuilder().AddText($"Poniżej pierwszego załamania nachylenie wynosi {Slope(asymptotes.InitialSlope)} dB/dek. Przy każdej częstotliwości załamania nachylenie zmienia się o ±20 dB/dek na człon pierwszego rzędu i o ±40 dB/dek na człon drugiego rzędu.").Build(),
            asymptotes.Corners.Select(corner => (MathNode)new MathNode.Text($"ω = {Number(corner.Frequency)} rad/s: nachylenie {Slope(corner.SlopeBefore)} → {Slope(corner.SlopeAfter)} dB/dek"))
                .DefaultIfEmpty(new MathNode.Text("brak załamań: nachylenie stałe " + Slope(asymptotes.InitialSlope) + " dB/dek"))));

        List<MathNode> sum =
        [
            new MathNode.Text($"L(ω) = 20·lg|K| + 20·m·lg ω = {Db(asymptotes.GainDb)} + {Slope(asymptotes.OriginPower)}·lg ω   (dla ω poniżej pierwszego załamania)"),
            .. asymptotes.Corners.Select(corner => (MathNode)new MathNode.Text($"L({Number(corner.Frequency)}) = {Db(corner.MagnitudeDb)} dB")),
        ];
        steps.Add(new SolutionStep(steps.Count + 1, "Suma asymptot", "bode.sum",
            new RichTextBuilder().AddText("Asymptota modułu to linia łamana: zaczyna się prostą o nachyleniu 20·m dB/dek, a w każdym załamaniu zmienia nachylenie. Wartość w kolejnym załamaniu to wartość w poprzednim plus nachylenie razy liczba dekad między nimi.").Build(),
            sum));

        List<string> verified = [];
        List<string> warnings = [];
        if (Check(asymptotes))
        {
            verified.Add("porównanie z dokładnym modułem |G(jω)|");
        }
        else
        {
            warnings.Add("Asymptota nie zgadza się z dokładnym modułem z dużej odległości od załamań; sprawdź transmitancję.");
        }

        if (asymptotes.Terms.Any(term => term.RightHalfPlane))
        {
            warnings.Add("Pierwiastek w prawej półpłaszczyźnie: moduł jest taki jak dla pierwiastka lustrzanego, ale faza jest inna, a układ nie jest stabilny.");
        }

        if (asymptotes.Terms.Any(term => term is { Kind: BodeTermKind.SecondOrder, Damping: < 0.7071 }))
        {
            warnings.Add("Człon drugiego rzędu o małym tłumieniu (ζ < 0,707) ma rezonans: wykres dokładny wznosi się ponad asymptotę przy ωₙ.");
        }

        return new Solution($"Charakterystyka asymptotyczna dla {UnicodeFormatter.Format(DisplayBuilder.FromRational(transfer))}", "Wykres Bodego, asymptoty", steps, ResultMatrix(asymptotes), warnings, verified);
    }

    // The table of the corners: frequency, value of the asymptote, slope after the corner.
    private static MathNode ResultMatrix(BodeAsymptotes asymptotes)
    {
        List<ValueList<MathNode>> rows = [new ValueList<MathNode>([new MathNode.Text("ω [rad/s]"), new MathNode.Text("L [dB]"), new MathNode.Text("nachylenie po [dB/dek]")])];
        rows.AddRange(asymptotes.Corners.Select(corner => new ValueList<MathNode>([new MathNode.Text(Number(corner.Frequency)), new MathNode.Text(Db(corner.MagnitudeDb)), new MathNode.Text(Slope(corner.SlopeAfter))])));
        if (asymptotes.Corners.IsEmpty)
        {
            rows.Add(new ValueList<MathNode>([new MathNode.Text("—"), new MathNode.Text(Db(asymptotes.GainDb) + " (dla ω = 1)"), new MathNode.Text(Slope(asymptotes.InitialSlope))]));
        }

        return new MathNode.Matrix(new ValueList<ValueList<MathNode>>(rows));
    }

    // The asymptote must agree with the exact magnitude well below the first corner and well above the last one.
    private static bool Check(BodeAsymptotes asymptotes)
    {
        double low = asymptotes.Corners.IsEmpty ? 1 : asymptotes.Corners[0].Frequency / 1000;
        double high = asymptotes.Corners.IsEmpty ? 10 : asymptotes.Corners[^1].Frequency * 1000;
        foreach (double omega in new[] { low, low * 3, high, high / 3 })
        {
            double exact = FrequencyResponse.MagnitudeDbAt(asymptotes.Transfer, omega);
            if (!(Math.Abs(exact - asymptotes.MagnitudeDbAt(omega)) < CheckToleranceDb))
            {
                return false;
            }
        }

        return true;
    }

    private static MathNode Function() =>
        MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s")));

    // K · s^m · Π(1 + s/z) / Π(1 + s/p), written with the numbers of this transfer.
    private static MathNode BodeForm(BodeAsymptotes asymptotes)
    {
        MathNode s = new MathNode.Symbol("s");
        List<MathNode> top = [MathNode.FromNumber(asymptotes.Gain)];
        if (asymptotes.OriginPower > 0)
        {
            top.Add(asymptotes.OriginPower == 1 ? s : new MathNode.Power(s, new MathNode.Number(asymptotes.OriginPower)));
        }

        top.AddRange(asymptotes.Terms.Where(term => term.InNumerator).Select(Factor));
        List<MathNode> bottom = [.. asymptotes.Terms.Where(term => !term.InNumerator).Select(Factor)];
        if (asymptotes.OriginPower < 0)
        {
            bottom.Insert(0, asymptotes.OriginPower == -1 ? s : new MathNode.Power(s, new MathNode.Number(-asymptotes.OriginPower)));
        }

        MathNode numerator = top.Count == 1 ? top[0] : MathNode.ProductOf(top);
        return bottom.Count == 0 ? numerator : new MathNode.Fraction(numerator, bottom.Count == 1 ? bottom[0] : MathNode.ProductOf(bottom));
    }

    private static MathNode Factor(BodeTerm term)
    {
        MathNode s = new MathNode.Symbol("s");
        MathNode corner = new MathNode.Text(Number(term.Frequency));
        MathNode body = term.Kind == BodeTermKind.FirstOrder
            ? MathNode.SumOf(MathNode.Plus(new MathNode.Number(1)), term.RightHalfPlane ? MathNode.Minus(new MathNode.Fraction(s, corner)) : MathNode.Plus(new MathNode.Fraction(s, corner)))
            : MathNode.SumOf(
                MathNode.Plus(new MathNode.Fraction(new MathNode.Power(s, new MathNode.Number(2)), new MathNode.Text(Number(term.Frequency * term.Frequency)))),
                MathNode.Plus(new MathNode.Fraction(MathNode.ProductOf(new MathNode.Text(Number(2 * term.Damping!.Value)), s), corner)),
                MathNode.Plus(new MathNode.Number(1)));
        MathNode group = new MathNode.Group(body);
        return term.Multiplicity == 1 ? group : new MathNode.Power(group, new MathNode.Number(term.Multiplicity));
    }

    private static string TermText(BodeTerm term)
    {
        string times = term.Multiplicity == 1 ? "" : $" ×{term.Multiplicity}";
        string side = term.InNumerator ? "zero (licznik)" : "biegun (mianownik)";
        string change = $"{Slope(term.SlopeChange / term.Multiplicity)} dB/dek na każdy";
        if (term.Kind == BodeTermKind.SecondOrder)
        {
            return $"człon drugiego rzędu, {side}{times}: ωₙ = {Number(term.Frequency)} rad/s, ζ = {Number(term.Damping!.Value)}; zmiana nachylenia {change}";
        }

        string half = term.RightHalfPlane ? ", w prawej półpłaszczyźnie" : "";
        return $"człon pierwszego rzędu, {side}{times}: ω = {Number(term.Frequency)} rad/s{half}; zmiana nachylenia {change}";
    }

    private static string OriginSentence(int power) => power switch
    {
        0 => "Nie ma pierwiastków w zerze, więc początkowe nachylenie wynosi 0 dB/dek.",
        < 0 => $"W zerze jest {-power}-krotny biegun (całkowanie), więc początkowe nachylenie wynosi {Slope(power)} dB/dek.",
        _ => $"W zerze jest {power}-krotne zero (różniczkowanie), więc początkowe nachylenie wynosi {Slope(power)} dB/dek.",
    };

    // The slope in dB per decade from a number of 20 dB steps: "+20", "−40", "0".
    private static string Slope(int units) => units == 0 ? "0" : (units > 0 ? "+" : "−") + (20 * Math.Abs(units)).ToString(CultureInfo.InvariantCulture);

    private static string Db(double value) => Number(value);

    // A number with at most three decimals, a comma, a real minus sign.
    private static string Number(double value)
    {
        double rounded = Math.Round(value, 3);
        string text = Math.Abs(rounded).ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');
        return rounded < 0 && text != "0" ? "−" + text : text;
    }
}
