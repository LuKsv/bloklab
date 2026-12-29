// Biblioteki: niezmienne tablice, atrybuty, algebra dokładna, wzory, funkcje czasu i kroki.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The inverse transform by partial fractions and the table (docs/MATH.md §12.5, LTR-014): a quadratic s² + ps + q with Δ &lt; 0 is
/// written as (s + σ)² + ω² (σ = p/2, ω² = q − p²/4), the numerator A·s + B as A(s + σ) + (B − Aσ), then T10 and T9 with W2
/// (the factor ω/ω): A·e^(−σt)cos ωt + (B − Aσ)/ω·e^(−σt)sin ωt, in the form of D28. A double factor ((s + σ)² + ω²)² goes through
/// T13 and T14. Linear factors go through T5 and T6. The coefficients come from <see cref="CoefficientComparison"/>.
/// </summary>
// Odwrotna transformata z tablicy: ułamki proste i dopełnienie trójmianu do kwadratu.
public static class CompletingSquare
{
    // Symbol s do wzorów.
    private static readonly MathNode S = new MathNode.Symbol("s");

    /// <summary>The original of one simple fraction; false for a quadratic factor with real roots or a power above 2.</summary>
    // Oryginał jednego ułamka prostego z tablicy.
    public static bool TryInvert(FractionPart part, [NotNullWhen(true)] out TimeExpr? original)
    {
        // Ułamek musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Na start brak oryginału.
        original = null;
        // Czynnik liniowy: tablica T5/T6.
        if (part.Factor.Degree == 1)
        {
            // A/(s − p)ʲ ↔ A·tʲ⁻¹e^(pt)/(j − 1)! (T6).
            BigRational p = -part.Factor.Coefficients[1];
            // Licznik ułamka (stała).
            BigRational c = part.Numerator.IsZero ? BigRational.Zero : part.Numerator.Coefficients[^1];
            // Oryginał: stała/(j − 1)! · tʲ⁻¹ · e^(pt).
            original = TimeExpr.Of(new TimeWave(ParamValue.Of(c / Factorial(part.Power - 1)), part.Power - 1, ParamValue.Of(p)));
            // Udało się.
            return true;
        }

        // Trójmian musi mieć postać (s + σ)² + ω², a potęga co najwyżej 2.
        if (!TryShape(part.Factor, out BigRational sigma, out BigRational omegaSquared) || part.Power > 2)
        {
            // Poza tablicą.
            return false;
        }

        // Licznik rozdzielony na część przy (s + σ) i resztę.
        (BigRational a, BigRational rest) = Split(part.Numerator, sigma);
        // ω jako pierwiastek (może być niewymierny).
        RationalFunction omega = Surds.Sqrt(omegaSquared);
        // Wykładnik zaniku −σ.
        RationalFunction rate = ParamValue.Of(-sigma);
        // Współczynnik przy cosinusie.
        RationalFunction aValue = ParamValue.Of(a);
        // Reszta licznika (przy sinusie).
        RationalFunction restValue = ParamValue.Of(rest);
        // Trójmian w pierwszej potędze.
        if (part.Power == 1)
        {
            // Oryginał: e^(−σt)(A cos ωt + reszta/ω · sin ωt).
            original = TimeExpr.Of(
                new TimeWave(aValue, 0, rate, WaveShape.Cosine, omega),
                new TimeWave(Surds.Reduce(restValue / omega), 0, rate, WaveShape.Sine, omega));
            // Udało się.
            return true;
        }

        // u/(u² + ω²)² ↔ t·sin ωt/(2ω) (T13); 1/(u² + ω²)² ↔ (sin ωt/ω − t·cos ωt)/(2ω²) (T9, T14), all times e^(−σt) (W2).
        RationalFunction two = ParamValue.Of(new BigRational(2));
        // ω² jako wartość.
        RationalFunction w2 = ParamValue.Of(omegaSquared);
        // Oryginał czynnika podwójnego z T13 i T14.
        original = TimeExpr.Of(
            new TimeWave(Surds.Reduce(aValue / (two * omega)), 1, rate, WaveShape.Sine, omega),
            new TimeWave(Surds.Reduce(restValue / (two * w2 * omega)), 0, rate, WaveShape.Sine, omega),
            new TimeWave(Surds.Reduce(-(restValue / (two * w2))), 1, rate, WaveShape.Cosine, omega));
        // Udało się.
        return true;
    }

    /// <summary>The original of F(s) by simple fractions and the table, without the steps (e.g. s/(s² + 1)² ↔ (t/2) sin t); false when it cannot be done.</summary>
    // Sam oryginał przez ułamki proste i tablicę (bez kroków).
    public static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out TimeExpr? original)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak oryginału.
        original = null;
        // Przygotowanie i rozkład na ułamki…
        if (!InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out _)
            || prepared.Numerator.IsZero
            || !CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out ImmutableArray<FractionPart>? found))
        {
            // …nie wyszło.
            return false;
        }

        // Suma oryginałów ułamków.
        TimeExpr sum = TimeExpr.Zero;
        // Każdy niezerowy ułamek…
        foreach (FractionPart part in found.Value.Where(part => !part.Numerator.IsZero))
        {
            // …spoza tablicy…
            if (!TryInvert(part, out TimeExpr? piece))
            {
                // …koniec.
                return false;
            }

            // …dodany.
            sum += piece;
        }

        // Impulsy plus suma razy stała.
        original = prepared.Impulses + sum.Times(ParamValue.Of(prepared.Constant));
        // Sukces.
        return true;
    }

    /// <summary>The solution „Ułamki proste i tablica” of F(s); false with a Polish message when it cannot be done or a check fails.</summary>
    // Tłumaczy odwrotną transformatę krok po kroku przez ułamki proste i tablicę.
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak rozwiązania.
        solution = null;
        // Przygotowanie: część całkowita i rozkład mianownika.
        if (!InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out message))
        {
            // Przygotowanie się nie udało.
            return false;
        }

        // Bez ułamków albo bez rozkładu metoda nie działa.
        if (prepared.Numerator.IsZero || !CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out ImmutableArray<FractionPart>? found))
        {
            // Komunikat: mianownik nie rozkłada się dokładnie.
            message = "Mianownik nie rozkłada się dokładnie, więc ułamków prostych nie da się wyznaczyć dokładnie.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Tylko niezerowe ułamki.
        ImmutableArray<FractionPart> parts = [.. found.Value.Where(part => !part.Numerator.IsZero)];
        // Kroki zaczynamy od przygotowania.
        var steps = new List<SolutionStep>(prepared.Steps);
        // Krok: ułamki proste z porównania współczynników.
        steps.Add(Step(steps.Count + 1, "Ułamki proste", "laplace.table.fractions", "Współczynniki rozkładu wyznaczamy porównaniem współczynników (albo residuami).",
            MathNode.EquationOf(new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S)), Sum(parts.Select(Fraction)))));
        // Suma oryginałów.
        TimeExpr sum = TimeExpr.Zero;
        // Dla każdego ułamka.
        foreach (FractionPart part in parts)
        {
            // Gdy ułamka nie ma w tablicy, kończymy.
            if (!TryInvert(part, out TimeExpr? piece))
            {
                // Komunikat: za wysoka potęga, użyj residuów.
                message = "Czynnik zespolony w potędze wyższej niż 2 nie jest w tablicy; użyj metody residuów albo splotu.";
                // Kończymy bez rozwiązania.
                return false;
            }

            // Dodajemy oryginał ułamka.
            sum += piece;
            // Trójmian: trzy kroki dopełnienia do kwadratu.
            if (part.Factor.Degree == 2)
            {
                // Dodajemy kroki trójmianu.
                steps.AddRange(QuadraticSteps(steps.Count + 1, part, piece));
            }
            // Czynnik liniowy.
            else
            {
                // Jeden krok z tablicy T5 albo T6.
                steps.Add(Step(steps.Count + 1, "Ułamek z czynnikiem liniowym", "laplace.table.linear",
                    part.Power == 1 ? "Z tablicy (T5): ℒ⁻¹[1/(s − a)] = e^(at)." : "Z tablicy (T6): ℒ⁻¹[n!/(s − a)ⁿ⁺¹] = tⁿe^(at).",
                    MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(Fraction(part))), piece.ToMathNode())));
            }
        }

        // Stała przed ułamkami.
        RationalFunction constant = ParamValue.Of(prepared.Constant);
        // Oryginał: impulsy z części całkowitej + suma razy stała.
        TimeExpr original = prepared.Impulses + sum.Times(constant);
        // Nazwa f(t) do wzorów.
        MathNode name = MathNode.RowOf(new MathNode.Symbol("f"), new MathNode.Group(new MathNode.Symbol("t")));
        // Krok: suma oryginałów.
        steps.Add(Step(steps.Count + 1, "Suma", "laplace.table.sum", "Dodajemy oryginały ułamków i mnożymy przez stałą sprzed ℒ⁻¹.", MathNode.EquationOf(name, original.ToMathNode())));
        // Postać zwinięta wyniku (null, gdy nie ma czego zwijać).
        MathNode? folded = TimeFolding.Of(original);
        // Krok z wynikiem: postać rozwinięta i zwinięta.
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(name, original.ToMathNode()), folded is null ? null : MathNode.EquationOf(name, folded)));
        // Pierwsze sprawdzenie: transformata wyniku daje funkcję wyjściową.
        bool transform = PropertyTransform.TryTransform(original, out DelayedImage? image) && image.Delay.IsZero && Surds.Reduce(image.Function - function).IsZero;
        // Krok sprawdzenia transformatą.
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "transformata wyniku", SolutionBlocks.Transform, transform, "Liczymy ℒ[f(t)] z tablicy i porównujemy z F(s)."));
        // Metody, którymi wynik sprawdzono.
        var verified = new List<string> { "transformata wyniku" };
        // Drugie sprawdzenie: residua (domyślnie zgodne, gdy metoda nie działa).
        bool residues = true;
        // Liczymy wynik metodą residuów.
        if (ResidueInverse.TrySolve(function, out _, out _, out TimeExpr? second, out _))
        {
            // Wyniki muszą być równe.
            residues = second == original;
            // Krok sprawdzenia residuami.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "metoda residuów", "wynikiem metody residuów", residues, "Ten sam oryginał liczymy residuami.",
                MathNode.EquationOf(name, second.ToMathNode())));
            // Zapisujemy metodę.
            verified.Add("metoda residuów");
        }

        // Wartości początkowa i końcowa z twierdzeń granicznych (W10, W11).
        ValueCheck values = InverseChecks.AddValues(steps, function, original, verified);
        // Gdy sprawdzenie nie przeszło, nie pokazujemy wyniku.
        if (!transform || !residues || !values.Agrees)
        {
            // Komunikat o błędzie programu.
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Gotowe rozwiązanie.
        solution = new Solution("Transformata odwrotna", "ułamki proste i tablica", steps, MathNode.EquationOf(name, original.ToMathNode()), verifiedBy: verified);
        // Udało się.
        return true;
    }

    // Trzy kroki dla trójmianu: dopełnienie, rozdzielenie licznika, dopasowanie do tablicy.
    private static IEnumerable<SolutionStep> QuadraticSteps(int number, FractionPart part, TimeExpr original)
    {
        // σ i ω² z trójmianu.
        TryShape(part.Factor, out BigRational sigma, out BigRational omegaSquared);
        // Współczynnik p trójmianu s² + ps + q.
        BigRational p = part.Factor.Coefficients[1];
        // Współczynnik q.
        BigRational q = part.Factor.Coefficients[2];
        // Wzór s + σ.
        MathNode shifted = Poly(UnivariatePolynomial.FromCoefficients([BigRational.One, sigma]));
        // Wzór ω (z pierwiastkiem, gdy trzeba).
        MathNode omega = Surds.Rewrite(DisplayBuilder.FromRational(Surds.Sqrt(omegaSquared)));
        // Wzór (s + σ)² + ω².
        MathNode square = MathNode.SumOf(MathNode.Plus(new MathNode.Power(new MathNode.Group(shifted), new MathNode.Number(2))), MathNode.Plus(new MathNode.Power(Wrap(omega), new MathNode.Number(2))));
        // Krok: dopełnienie do kwadratu.
        yield return Step(number, "Dopełnienie do kwadratu", "laplace.table.square",
            $"Δ = p² − 4q < 0, więc trójmian nie ma pierwiastków rzeczywistych. Dopełniamy do kwadratu: s² + ps + q = (s + p/2)² + q − p²/4, tu σ = {Show(sigma)}, ω² = {Show(omegaSquared)}.",
            MathNode.EquationOf(Poly(part.Factor),
                MathNode.SumOf(MathNode.Plus(new MathNode.Power(new MathNode.Group(shifted), new MathNode.Number(2))), MathNode.Minus(MathNode.FromNumber((p / 2) * (p / 2))), MathNode.Plus(MathNode.FromNumber(q))),
                square));
        // Licznik rozdzielony na A i resztę.
        (BigRational a, BigRational rest) = Split(part.Numerator, sigma);
        // Mianownik ułamka po dopełnieniu (w potędze, gdy podwójny).
        MathNode denominator = part.Power == 1 ? square : new MathNode.Power(new MathNode.Group(square), new MathNode.Number(part.Power));
        // Składniki po rozdzieleniu.
        var pieces = new List<MathNode.SumTerm>();
        // Część z (s + σ), gdy A nie jest zerem.
        if (!a.IsZero)
        {
            // Licznik A(s + σ) (bez jedynki).
            MathNode top = a.Abs() == BigRational.One ? shifted : MathNode.ProductOf(MathNode.FromNumber(a.Abs()), new MathNode.Group(shifted));
            // Ułamek ze znakiem.
            pieces.Add(new MathNode.SumTerm(a.Sign < 0, new MathNode.Fraction(top, denominator)));
        }

        // Część stała, gdy reszta nie jest zerem.
        if (!rest.IsZero)
        {
            // Ułamek z resztą w liczniku.
            pieces.Add(new MathNode.SumTerm(rest.Sign < 0, new MathNode.Fraction(MathNode.FromNumber(rest.Abs()), denominator)));
        }

        // Jeden dodatni składnik bez sumy, inaczej suma.
        MathNode split = pieces is [{ Negative: false } only] ? only.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(pieces));
        // Krok: rozdzielenie licznika.
        yield return Step(number + 1, "Rozdzielenie licznika", "laplace.table.numerator",
            $"Licznik A·s + B zapisujemy jako A(s + σ) + (B − Aσ): tu A = {Show(a)}, B − Aσ = {Show(rest)}.",
            MathNode.EquationOf(Fraction(part), split));
        // Opis dopasowania zależy od potęgi trójmianu.
        string table = part.Power == 1
            ? "Pierwszy ułamek to T10, drugi T9 po pomnożeniu i podzieleniu przez ω (W2: przesunięcie w s o σ daje mnożnik e^(−σt))."
            : "Czynnik podwójny: T13 (t·sin ωt ↔ 2ωs/(s² + ω²)²) i T14 (t·cos ωt ↔ (s² − ω²)/(s² + ω²)²) z T9, oraz W2 (mnożnik e^(−σt)).";
        // Krok: dopasowanie do tablicy i oryginał.
        yield return Step(number + 2, "Dopasowanie do tablicy", "laplace.table.match", table,
            MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(Fraction(part))), original.ToMathNode()));
    }

    // Odczytuje σ = p/2 i ω² = q − σ²; trójmian musi mieć pierwiastki zespolone.
    private static bool TryShape(UnivariatePolynomial factor, out BigRational sigma, out BigRational omegaSquared)
    {
        // σ to połowa współczynnika przy s.
        sigma = factor.Coefficients[1] / 2;
        // ω² z dopełnienia do kwadratu.
        omegaSquared = factor.Coefficients[2] - (sigma * sigma);
        // Warunek: stopień 2, współczynnik wiodący 1, ω² > 0.
        return factor.Degree == 2 && factor.LeadingCoefficient == BigRational.One && omegaSquared.Sign > 0;
    }

    // A·s + B = A(s + σ) + (B − Aσ).
    private static (BigRational A, BigRational Remainder) Split(UnivariatePolynomial numerator, BigRational sigma)
    {
        // A: współczynnik przy s (albo zero).
        BigRational a = numerator.Degree == 1 ? numerator.Coefficients[0] : BigRational.Zero;
        // B: wyraz wolny (albo zero).
        BigRational b = numerator.IsZero ? BigRational.Zero : numerator.Coefficients[^1];
        // Zwracamy A i B − Aσ.
        return (a, b - (a * sigma));
    }

    // Ułamek prosty jako wzór.
    private static MathNode Fraction(FractionPart part)
    {
        // Wzór czynnika.
        MathNode inner = Poly(part.Factor);
        // Samo s bez nawiasu.
        bool bare = part.Factor.Degree == 1 && part.Factor.Coefficients[1].IsZero;
        // Mianownik w potędze, z nawiasem gdy trzeba.
        MathNode bottom = part.Power == 1 ? inner : new MathNode.Power(bare ? inner : new MathNode.Group(inner), new MathNode.Number(part.Power));
        // Licznik nad mianownikiem.
        return new MathNode.Fraction(Poly(part.Numerator), bottom);
    }

    // Nawias wokół wzoru, chyba że to liczba, symbol albo pierwiastek.
    private static MathNode Wrap(MathNode node) => node is MathNode.Number or MathNode.Symbol or MathNode.Root ? node : new MathNode.Group(node);

    // Suma wzorów (jeden wzór bez sumy).
    private static MathNode Sum(IEnumerable<MathNode> nodes)
    {
        // Lista wzorów.
        MathNode[] list = [.. nodes];
        // Jeden wzór albo suma.
        return list.Length == 1 ? list[0] : MathNode.SumOf([.. list.Select(MathNode.Plus)]);
    }

    // Liczba jako tekst.
    private static string Show(BigRational value) => UnicodeFormatter.Format(MathNode.FromNumber(value));

    // Wielomian jako wzór.
    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    // Silnia n.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(System.Numerics.BigInteger.One, (acc, i) => acc * i));

    // Krok rozwiązania.
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
