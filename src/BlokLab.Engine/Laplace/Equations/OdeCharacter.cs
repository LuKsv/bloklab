// Kolekcje niezmienne i kultura; potem algebra, wzory i rozwiązania.
using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The step „Uwagi: charakter rozwiązania” (LRR-017): the poles of the characteristic polynomial and what they mean
/// (aperiodic, critical, damped or undamped oscillation, unstable), the time constant, ω₀ and ζ for order 2, the transient
/// and the steady part of the result, and the final value from W11 when the theorem applies. Numeric equations only.
/// </summary>
// Krok uwag: bieguny, rodzaj przebiegu, stała czasowa, ω₀ i ζ, składowe przejściowa i ustalona.
public static class OdeCharacter
{
    /// <summary>The rule id of the step.</summary>
    // Identyfikator reguły kroku.
    public const string RuleId = "uwagi.charakter";

    /// <summary>The step for the equation, its transform X(s) and its result; null when a coefficient is a parameter.</summary>
    // Krok uwag albo null przy parametrach.
    public static SolutionStep? Step(int number, LinearOde ode, RationalFunction transform, ImmutableArray<ParamTimeTerm> result)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Transformata nie może być null.
        ArgumentNullException.ThrowIfNull(transform);
        // Współczynniki jako liczby…
        BigRational[] a = [.. ode.Coefficients.Select(ParamValue.AsNumber).OfType<BigRational>()];
        // …parametry…
        if (a.Length != ode.Coefficients.Length || result.Any(t => ParamValue.AsNumber(t.Rate) is null))
        {
            // …bez kroku.
            return null;
        }

        // Wzory.
        List<MathNode> formulas = [MathNode.EquationOf(SDisplay.Polynomial(ParamPolynomial.FromAscending(ode.Coefficients)), Num(BigRational.Zero))];
        // Opis.
        RichTextBuilder body = new RichTextBuilder().AddText("Charakter przebiegu wynika z biegunów, czyli pierwiastków wielomianu charakterystycznego. ");
        // Według rzędu.
        switch (a.Length - 1)
        {
            // Rząd 1.
            case 1:
                // Jeden biegun.
                FirstOrder(a, body, formulas);
                // Koniec.
                break;
            // Rząd 2.
            case 2:
                // Dwa bieguny, ω₀ i ζ.
                SecondOrder(a, body, formulas);
                // Koniec.
                break;
            // Wyższy rząd.
            default:
                // Z rozkładu na czynniki.
                HigherOrder(ode, body, formulas);
                // Koniec.
                break;
        }

        // Składowe przejściowa i ustalona, wartość końcowa.
        Parts(ode, transform, result, body, formulas);
        // Krok uwag.
        return new SolutionStep(number, "Uwagi: charakter rozwiązania", RuleId, body.Build(), formulas, kind: StepKind.Notes);
    }

    // Rząd 1: biegun s₁ = −a₀/a₁, stała czasowa T = 1/|s₁|.
    private static void FirstOrder(BigRational[] a, RichTextBuilder body, List<MathNode> formulas)
    {
        // Biegun.
        BigRational pole = -a[0] / a[1];
        // s₁ = wartość.
        formulas.Add(MathNode.EquationOf(Pole(1), Num(pole)));
        // Ujemny…
        if (pole.Sign < 0)
        {
            // …stała czasowa…
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol("T"), new MathNode.Fraction(Num(BigRational.One), new MathNode.Text("|s₁|")), Num(-BigRational.One / pole)));
            // …opis.
            body.AddText("Biegun rzeczywisty ujemny: przebieg aperiodyczny (wykładniczy, inercyjny), stabilny. Stała czasowa T = 1/|s₁|: po czasie T składowa przejściowa maleje e razy, po 3T–5T praktycznie zanika. ");
        }
        // Zero…
        else if (pole.IsZero)
        {
            // …granica.
            body.AddText("Biegun w zerze: układ na granicy stabilności (całkujący), składowa od bieguna nie zanika. ");
        }
        // Dodatni…
        else
        {
            // …niestabilny.
            body.AddText("Biegun rzeczywisty dodatni: przebieg niestabilny, rośnie wykładniczo. ");
        }
    }

    // Rząd 2: s² + 2ζω₀s + ω₀² po podzieleniu przez a₂.
    private static void SecondOrder(BigRational[] a, RichTextBuilder body, List<MathNode> formulas)
    {
        // 2ζω₀.
        BigRational twice = a[1] / a[2];
        // ω₀².
        BigRational square = a[0] / a[2];
        // Wyróżnik postaci unormowanej.
        BigRational delta = (twice * twice) - (4 * square);
        // Bieguny rzeczywiste wymierne (wyróżnik kwadratem)…
        if (delta.Sign >= 0 && Root(delta) is { } root)
        {
            // …pierwszy…
            BigRational first = (-twice + root) / 2;
            // …drugi…
            BigRational second = (-twice - root) / 2;
            // …zapis.
            formulas.Add(delta.IsZero
                ? MathNode.EquationOf(Pole(1), Pole(2), Num(first))
                : MathNode.RowOf(MathNode.EquationOf(Pole(1), Num(first)), new MathNode.Text(","), MathNode.EquationOf(Pole(2), Num(second))));
        }

        // Stabilny: oba współczynniki dodatnie.
        if (twice.Sign > 0 && square.Sign > 0)
        {
            // ω₀ i ζ.
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol("ω", "0"), Sqrt(square)));
            // ζ = (2ζω₀)/(2ω₀).
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol("ζ"), Root(square) is { } omega ? Num(twice / (2 * omega)) : new MathNode.Fraction(Num(twice / 2), Sqrt(square))));
            // Opis według ζ.
            if (delta.Sign > 0)
            {
                // ζ > 1.
                body.AddText("Dwa różne bieguny rzeczywiste ujemne (ζ > 1): przebieg aperiodyczny, stabilny, bez przeregulowania. ");
                // Stałe czasowe, gdy bieguny wymierne.
                if (Root(delta) is { } root2)
                {
                    // T₁ i T₂.
                    formulas.Add(MathNode.RowOf(
                        MathNode.EquationOf(new MathNode.Symbol("T", "1"), Num(2 / (twice - root2))), new MathNode.Text(","),
                        MathNode.EquationOf(new MathNode.Symbol("T", "2"), Num(2 / (twice + root2)))));
                }
            }
            // ζ = 1.
            else if (delta.IsZero)
            {
                // Krytyczny.
                body.AddText("Podwójny biegun rzeczywisty ujemny (ζ = 1): przebieg krytyczny (aperiodyczny krytyczny), najszybszy bez oscylacji. ");
                // Stała czasowa.
                formulas.Add(MathNode.EquationOf(new MathNode.Symbol("T"), Num(2 / twice)));
            }
            // 0 < ζ < 1.
            else
            {
                // Bieguny zespolone.
                formulas.Add(MathNode.RowOf(MathNode.EquationOf(new MathNode.Symbol("σ"), Num(-twice / 2)), new MathNode.Text(","), MathNode.EquationOf(new MathNode.Symbol("ω", "d"), Sqrt(square - (twice * twice / 4)))));
                // Stała czasowa obwiedni.
                formulas.Add(MathNode.EquationOf(new MathNode.Symbol("T"), new MathNode.Fraction(Num(BigRational.One), new MathNode.Text("|σ|")), Num(2 / twice)));
                // Opis.
                body.AddText("Bieguny zespolone sprzężone s = σ ± jω_d z σ < 0 (0 < ζ < 1): przebieg oscylacyjny tłumiony, stabilny; obwiednia e^(σt) maleje ze stałą czasową T = 1/|σ|. ");
            }
        }
        // Bez tłumienia…
        else if (twice.IsZero && square.Sign > 0)
        {
            // …ω₀ i ζ = 0.
            formulas.Add(MathNode.RowOf(MathNode.EquationOf(new MathNode.Symbol("ω", "0"), Sqrt(square)), new MathNode.Text(","), MathNode.EquationOf(new MathNode.Symbol("ζ"), Num(BigRational.Zero))));
            // Opis.
            body.AddText("Bieguny na osi urojonej s = ±jω₀ (ζ = 0): przebieg oscylacyjny nietłumiony, układ na granicy stabilności. ");
        }
        // Biegun w zerze, drugi ujemny…
        else if (square.IsZero && twice.Sign > 0)
        {
            // …granica.
            body.AddText("Jeden biegun w zerze, drugi ujemny: układ na granicy stabilności (całkujący z inercją). ");
        }
        // Reszta…
        else
        {
            // …niestabilny.
            body.AddText(delta.Sign < 0
                ? "Bieguny zespolone z dodatnią częścią rzeczywistą: przebieg oscylacyjny niestabilny, amplituda rośnie. "
                : "Biegun rzeczywisty dodatni (albo podwójny w zerze): przebieg niestabilny. ");
        }
    }

    // Wyższy rząd: czynniki wielomianu charakterystycznego.
    private static void HigherOrder(LinearOde ode, RichTextBuilder body, List<MathNode> formulas)
    {
        // Rozkład…
        if (!ParamFactorization.TryFactor(ParamPolynomial.FromAscending(ode.Coefficients), [], out _, out List<(ParamFactor Factor, int Power)>? factors, out _)
            || factors.Any(f => ParamValue.AsNumber(f.Factor.Pole) is null))
        {
            // …nie wyszedł.
            body.AddText("Wielomianu nie da się rozłożyć na czynniki wymierne, więc charakter oceniamy po samym wyniku. ");
            // Koniec.
            return;
        }

        // Numer bieguna.
        int index = 1;
        // Każdy czynnik…
        foreach ((ParamFactor factor, _) in factors)
        {
            // …biegun albo para…
            formulas.Add(factor.IsQuadratic
                ? MathNode.EquationOf(Pole(index), new MathNode.Text($"{Show(ParamValue.AsNumber(factor.Pole)!.Value)} ± j·{TextFormatter.Format(ParamValue.Node(factor.Omega))}"))
                : MathNode.EquationOf(Pole(index), Num(ParamValue.AsNumber(factor.Pole)!.Value)));
            // …dalej.
            index += factor.IsQuadratic ? 2 : 1;
        }

        // Części rzeczywiste biegunów.
        BigRational[] real = [.. factors.Select(f => ParamValue.AsNumber(f.Factor.Pole)!.Value)];
        // Opis stabilności.
        body.AddText(real.All(r => r.Sign < 0)
            ? "Wszystkie bieguny mają ujemną część rzeczywistą: układ stabilny, składowa przejściowa zanika; najwolniej zanika ta od bieguna najbliższego osi urojonej. "
            : real.Any(r => r.Sign > 0) || factors.Any(f => ParamValue.AsNumber(f.Factor.Pole)!.Value.IsZero && f.Power > 1)
                ? "Jest biegun z dodatnią częścią rzeczywistą (albo wielokrotny na osi urojonej): układ niestabilny. "
                : "Są pojedyncze bieguny na osi urojonej: układ na granicy stabilności. ");
        // Pary zespolone…
        if (factors.Any(f => f.Factor.IsQuadratic))
        {
            // …oscylacje.
            body.AddText("Pary biegunów zespolonych dają składowe oscylacyjne. ");
        }
    }

    // Składowa przejściowa (zanika), ustalona (zostaje) i wartość końcowa z W11.
    private static void Parts(LinearOde ode, RationalFunction transform, ImmutableArray<ParamTimeTerm> result, RichTextBuilder body, List<MathNode> formulas)
    {
        // Rośnie: dodatni wykładnik albo tⁿ przy niezanikającym wyrazie.
        bool growing = result.Any(t => ParamValue.AsNumber(t.Rate)!.Value.Sign > 0 || (ParamValue.AsNumber(t.Rate)!.Value.IsZero && t.Power > 0));
        // Składowa przejściowa.
        ParamTimeTerm[] transient = [.. result.Where(t => ParamValue.AsNumber(t.Rate)!.Value.Sign < 0)];
        // Składowa ustalona.
        ParamTimeTerm[] steady = [.. result.Where(t => ParamValue.AsNumber(t.Rate)!.Value.IsZero)];
        // Rosnący…
        if (growing)
        {
            // …brak stanu ustalonego.
            body.AddText("Wynik rośnie bez ograniczenia, więc nie ma stanu ustalonego.");
            // Koniec.
            return;
        }

        // x(t).
        string name = ode.Unknown;
        // Przejściowa.
        formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol(name, "przej"), new MathNode.Symbol("t")), TimeDisplay.Sum(transient)));
        // Ustalona.
        formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Symbol(name, "ust"), new MathNode.Symbol("t")), TimeDisplay.Sum(steady)));
        // Opis.
        body.AddText("Składowa przejściowa to wyrazy z e^(σt), σ < 0: zanikają. Składowa ustalona zostaje po ich zaniku. ");
        // Ustalona stała (albo zero): twierdzenie o wartości końcowej stosujemy…
        if (steady.All(t => t.Power == 0 && t.Shape == TimeShape.Plain))
        {
            // s jako funkcja.
            RationalFunction s = ParamPolynomial.S.ToRational();
            // sX(s).
            RationalFunction product = s * transform;
            // Wartość w s = 0.
            RationalFunction limit = product.Substitute(s.Variables.Single(), RationalFunction.Zero);
            // Granica lim_(s→0) sX(s).
            MathNode lim = new MathNode.Limit(MathNode.ProductOf(SDisplay.S, new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S)), SDisplay.S, Num(BigRational.Zero));
            // x(∞) = lim sX(s) = wartość.
            formulas.Add(MathNode.RowOf(MathNode.EquationOf(new MathNode.Evaluated(ode.UnknownSymbol, new MathNode.Text("∞")), lim, ParamValue.Signed(limit)), new MathNode.Text("  (W11)")));
            // Składowa ustalona z wyniku.
            RationalFunction constant = steady.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient);
            // Opis z porównaniem.
            body.AddText("Wszystkie bieguny sX(s) mają ujemną część rzeczywistą, więc wartość ustaloną daje twierdzenie o wartości końcowej (W11); ")
                .AddText(constant == limit ? "zgadza się ze składową ustaloną wyniku." : "nie zgadza się ze składową ustaloną wyniku: to błąd programu.");
        }
        // Ustalona oscylacyjna…
        else
        {
            // …W11 nie stosujemy.
            body.AddText("Składowa ustalona oscyluje (bieguny sX(s) na osi urojonej), więc twierdzenia o wartości końcowej (W11) nie stosujemy: granica x(t) dla t → ∞ nie istnieje.");
        }
    }

    // sₖ.
    private static MathNode Pole(int index) => new MathNode.Symbol("s", index.ToString(CultureInfo.InvariantCulture));

    // Pierwiastek wymierny albo null.
    private static BigRational? Root(BigRational value) =>
        ParamValue.SquareRoot(RationalFunction.Constant(value)) is { } root ? ParamValue.AsNumber(root) : null;

    // √q: liczba, gdy q to kwadrat, inaczej pierwiastek.
    private static MathNode Sqrt(BigRational value) =>
        Root(value) is { } root ? Num(root) : new MathNode.Root(Num(value));

    // Liczba jako tekst.
    private static string Show(BigRational value) => TextFormatter.Format(Num(value));

    // Liczba ze znakiem jako wzór.
    private static MathNode Num(BigRational value) => ParamValue.Signed(RationalFunction.Constant(value));
}
