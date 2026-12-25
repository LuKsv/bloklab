// Biblioteki: niezmienne tablice, atrybuty, Complex, algebra, transformata odwrotna i kroki.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The inverse transform when the denominator does not factor exactly (LTR-018, docs/MATH.md §12.8 point 6), e.g. 1/(s³ + s + 1):
/// the poles found numerically by <see cref="RootFinder"/>, the residues of F(s)e^(st) from Taylor series around each pole, every
/// value written with 4 significant digits and marked „wartości przybliżone (4 cyfry znaczące)”. The result is checked numerically
/// instead of exactly: by a simulation of the impulse response, by its transform at points of s and by the value theorems.
/// </summary>
// Odwrotna transformata z biegunami liczonymi numerycznie, gdy mianownik nie rozkłada się dokładnie.
public static class ApproximateInverse
{
    /// <summary>The marker written in every step with approximate values.</summary>
    // Dopisek przy każdej wartości przybliżonej.
    public const string Marker = "Wartości przybliżone (4 cyfry znaczące).";

    // Dopuszczalna różnica wyniku i symulacji.
    private const double SimulationTolerance = 1e-6;
    // Dopuszczalna różnica w punktach s i w twierdzeniach granicznych.
    private const double PointTolerance = 1e-9;

    // A simulation step longer than this part of the fastest time scale is not trusted (a stiff system).
    private const double TrustedStep = 0.05;

    // Symbol s do wzorów.
    private static readonly MathNode S = new MathNode.Symbol("s");
    // Symbol t do wzorów.
    private static readonly MathNode T = new MathNode.Symbol("t");

    /// <summary>f(t) with numeric poles; false with a Polish message when F has parameters or its denominator factors exactly.</summary>
    // Liczy oryginał przybliżony (bez kroków).
    public static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out ApproximateOriginal? original, [NotNullWhen(false)] out string? message) =>
        TrySolve(function, out _, out original, out message);

    /// <summary>The solution in the style of the classes with approximate values; false with a Polish message when the method cannot be used or a check fails.</summary>
    // Tłumaczy metodę residuów z biegunami przybliżonymi krok po kroku i sprawdza wynik.
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak rozwiązania.
        solution = null;
        // Liczymy bieguny i residua; błąd przekazujemy dalej.
        if (!TrySolve(function, out PreparedInverse? prepared, out ApproximateOriginal? original, out message))
        {
            // Metoda się nie udała.
            return false;
        }

        // Nazwa f(t).
        MathNode f = Name("f", T);
        // Wynik jako wzór.
        MathNode result = original.ToMathNode();
        // Lista kroków.
        var steps = new List<SolutionStep>
        {
            // Krok 1: dane i powód przejścia na wartości przybliżone.
            SolutionBlocks.Data(1, "Szukamy oryginału: f(t) = ? Mianownik nie rozkłada się dokładnie, więc bieguny i współczynniki policzymy numerycznie. " + Marker,
                MathNode.EquationOf(Name("F", S), DisplayBuilder.FromRational(function))),
        };

        // The factored denominator says nothing new when it is one factor written as it was.
        bool unchanged = prepared.Denominator.Factors is [{ Power: 1 }];
        // Kroki przygotowania bez pierwszego (i bez rozkładu, gdy nic nie zmienił).
        foreach (SolutionStep step in prepared.Steps.Skip(1).Where(step => !(unchanged && step.RuleId == "laplace.inverse.denominator")))
        {
            // Krok z nowym numerem.
            steps.Add(Renumber(step, steps.Count + 1));
        }

        // Mianownik rozwinięty.
        UnivariatePolynomial denominator = prepared.Denominator.Expand();
        // Jego pochodna D′(s) do wzoru na residuum.
        UnivariatePolynomial derivative = denominator.Derivative();
        // Skala współczynników (do pomijania szumu).
        double scale = original.Scale(1);
        // Krok: bieguny.
        steps.Add(PolesStep(steps.Count + 1, prepared, original));
        // Dla każdego bieguna.
        foreach (ApproximatePole pole in original.Poles)
        {
            // Krok: residuum w biegunie.
            steps.Add(PoleStep(steps.Count + 1, pole, prepared.Numerator, derivative, scale));
        }

        // Dopisek o stałej, gdy nie jest jedynką.
        string constant = prepared.Constant == BigRational.One ? string.Empty : $" i mnożymy przez stałą {UnicodeFormatter.Format(MathNode.FromNumber(prepared.Constant))} sprzed ℒ⁻¹";
        // Krok: suma residuów.
        steps.Add(Step(steps.Count + 1, "Suma residuów", "laplace.approximate.sum",
            "Dodajemy residua (para sprzężona daje razem 2·Re)" + constant + (prepared.Impulses.IsZero ? "." : "; dopisujemy impulsy z części całkowitej.") + " " + Marker,
            MathNode.EquationOf(f, result)));
        // Krok z wynikiem przybliżonym.
        steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "blocks.result", Text("Wynik przybliżony. " + Marker), [MathNode.EquationOf(f, result)], kind: StepKind.Result));
        // Krok z uwagami.
        steps.Add(SolutionBlocks.Notes(steps.Count + 1, Notes(original, prepared)));

        // Lista metod sprawdzenia.
        List<string> verifiedBy = [];
        // Na start wszystko zgodne.
        bool agrees = true;
        // Sprawdzenie symulacją, gdy da się ją wiarygodnie przeprowadzić.
        if (SimulationCheck(steps.Count + 1, prepared, denominator, original) is { } simulation)
        {
            // Krok symulacji.
            steps.Add(simulation.Step);
            // Wynik symulacji.
            agrees &= simulation.Agrees;
            // Zapisujemy metodę.
            verifiedBy.Add("symulacja numeryczna");
        }

        // Sprawdzenie transformatą w kilku punktach s.
        (SolutionStep pointStep, bool pointsAgree) = PointCheck(steps.Count + 1, function, prepared, original);
        // Krok sprawdzenia w punktach.
        steps.Add(pointStep);
        // Wynik sprawdzenia.
        agrees &= pointsAgree;
        // Zapisujemy metodę.
        verifiedBy.Add("transformata wyniku w punktach");
        // f(0) z wyniku (szum zaokrągleń zerujemy).
        double atZero = Clean(original.Evaluate(0), original.Scale(prepared.Constant.ToDouble()));
        // Twierdzenie o wartości początkowej.
        ValueTheoremResult initial = ValueTheorems.Initial(function);
        // Stosujemy je, gdy ma sens i nie ma impulsów.
        if (initial.Applicable == true && initial.Value is { } start && prepared.Impulses.IsZero)
        {
            // Wartość oczekiwana lim sF(s).
            BigRational expected = Constant(start);
            // Porównanie z wynikiem.
            bool initialAgrees = Close(atZero, expected.ToDouble());
            // Krok sprawdzenia wartości początkowej.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość początkowa", SolutionBlocks.InitialValueTheorem, initialAgrees,
                $"Z wyniku f(0⁺) = {ApproximateDisplay.Text(atZero)}; lim sF(s) dla s → ∞ = {UnicodeFormatter.Format(MathNode.FromNumber(expected))}. {Marker}"));
            // Wynik sprawdzenia.
            agrees &= initialAgrees;
            // Zapisujemy metodę.
            verifiedBy.Add("twierdzenie o wartości początkowej");
        }

        // Twierdzenie o wartości końcowej.
        ValueTheoremResult final = ValueTheorems.Final(function);
        // Stosujemy je, gdy ma sens.
        if (final.Applicable == true && final.Value is { } end)
        {
            // All other poles decay; only a simple pole at 0 leaves a constant.
            double atInfinity = prepared.Constant.ToDouble() * original.Poles.Where(pole => pole.Value == Complex.Zero).Sum(pole => pole.Coefficients[0].Real);
            // Wartość oczekiwana.
            BigRational expected = Constant(end);
            // Porównanie z wynikiem.
            bool finalAgrees = Close(atInfinity, expected.ToDouble());
            // Krok sprawdzenia wartości końcowej.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość końcowa", SolutionBlocks.FinalValueTheorem, finalAgrees,
                $"Z wyniku f(∞) = {ApproximateDisplay.Text(Clean(atInfinity, original.Scale(prepared.Constant.ToDouble())))} (składniki z biegunami w lewej półpłaszczyźnie zanikają); lim sF(s) dla s → 0 = {UnicodeFormatter.Format(MathNode.FromNumber(expected))}. {Marker}"));
            // Wynik sprawdzenia.
            agrees &= finalAgrees;
            // Zapisujemy metodę.
            verifiedBy.Add("twierdzenie o wartości końcowej");
        }

        // Gdy któreś sprawdzenie nie przeszło, nie pokazujemy wyniku.
        if (!agrees)
        {
            // Komunikat o błędzie programu.
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Gotowe rozwiązanie z ostrzeżeniem o wartościach przybliżonych.
        solution = new Solution("Transformata odwrotna", "metoda residuów, wartości przybliżone", steps, MathNode.EquationOf(f, result),
            warnings: ["Wynik przybliżony: mianownik nie rozkłada się dokładnie, więc bieguny i współczynniki policzono numerycznie (4 cyfry znaczące)."],
            verifiedBy: verifiedBy);
        // Udało się.
        return true;
    }

    /// <summary>
    /// The coefficients c₀ … cₙ₋₁ of Res[N(s)/D(s)·e^(st)] = Σ cₘtᵐe^(pt) at a pole p of multiplicity n: with D(s) = (s − p)ⁿQ(s) and
    /// N/Q = Σ gⱼ(s − p)ʲ, cₘ = gₙ₋₁₋ₘ/m!. The Taylor coefficients of N and D come from repeated division by (s − p).
    /// </summary>
    // Współczynniki residuum w biegunie wielokrotnym z szeregów Taylora licznika i mianownika.
    internal static ImmutableArray<Complex> Coefficients(UnivariatePolynomial numerator, UnivariatePolynomial denominator, Complex pole, int multiplicity)
    {
        // Szereg Taylora licznika wokół bieguna.
        Complex[] top = Taylor(numerator, pole, multiplicity);
        // Szereg Taylora mianownika (dwa razy więcej wyrazów).
        Complex[] bottom = Taylor(denominator, pole, 2 * multiplicity);
        // Mianownik podzielony przez (s − p)ⁿ: wyrazy od n-tego.
        Complex[] q = bottom[multiplicity..];
        // Szereg ilorazu N/Q.
        var g = new Complex[multiplicity];
        // Kolejne wyrazy ilorazu.
        for (int j = 0; j < multiplicity; j++)
        {
            // Wyraz licznika.
            Complex sum = top[j];
            // Odejmujemy już znane wyrazy.
            for (int i = 1; i <= j; i++)
            {
                // Splot wyrazów mianownika i ilorazu.
                sum -= q[i] * g[j - i];
            }

            // Dzielimy przez pierwszy wyraz mianownika.
            g[j] = sum / q[0];
        }

        // Współczynniki przy tᵐ.
        var coefficients = new Complex[multiplicity];
        // Silnia m.
        double factorial = 1;
        // Dla każdej potęgi t.
        for (int m = 0; m < multiplicity; m++)
        {
            // Następna silnia.
            factorial *= Math.Max(1, m);
            // cₘ = g₍ₙ₋₁₋ₘ₎/m!.
            coefficients[m] = g[multiplicity - 1 - m] / factorial;
        }

        // Zwracamy współczynniki.
        return [.. coefficients];
    }

    // Przygotowanie i bieguny przybliżone; działa tylko, gdy mianownik nie rozkłada się dokładnie.
    private static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out PreparedInverse? prepared, [NotNullWhen(true)] out ApproximateOriginal? original, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak wyniku.
        original = null;
        // Przygotowanie: część całkowita i rozkład mianownika.
        if (!InversePreparation.TryPrepare(function, out prepared, out message))
        {
            // Przygotowanie się nie udało.
            return false;
        }

        // Dokładny rozkład albo brak ułamka: tę metodę pomijamy.
        if (prepared.Numerator.IsZero || prepared.Denominator.IsExact)
        {
            // Komunikat: wynik liczymy dokładnie.
            message = "Mianownik rozkłada się dokładnie na czynniki, więc oryginał liczymy dokładnie metodą residuów, bez wartości przybliżonych.";
            // Bez przygotowania na wyjściu.
            prepared = null;
            // Kończymy.
            return false;
        }

        // Mianownik rozwinięty.
        UnivariatePolynomial denominator = prepared.Denominator.Expand();
        // Lista biegunów.
        List<ApproximatePole> poles = [];
        // Dla każdego czynnika.
        foreach (ExactFactor factor in prepared.Denominator.Factors)
        {
            // Pierwiastki: dokładne (górny z pary pierwszy) albo przybliżone w ustalonej kolejności.
            IEnumerable<(Complex Value, ExactComplex? Exact)> roots = factor.IsExact
                ? factor.Roots.OrderByDescending(root => root.Imaginary.Sign).Select(root => (root.ToApproximate(), (ExactComplex?)root))
                : Ordered(factor.ApproximateRoots).Select(root => (root, (ExactComplex?)null));
            // Dla każdego pierwiastka.
            foreach ((Complex value, ExactComplex? exact) in roots)
            {
                // Współczynniki residuum w tym biegunie.
                ImmutableArray<Complex> coefficients = Coefficients(prepared.Numerator, denominator, value, factor.Power);
                // Liczby nieskończone albo NaN to błąd numeryczny.
                if (coefficients.Any(c => !double.IsFinite(c.Real) || !double.IsFinite(c.Imaginary)))
                {
                    // Komunikat: bieguny za blisko siebie.
                    message = "Residuów nie udało się policzyć numerycznie (bieguny leżą za blisko siebie albo współczynniki są za duże). Uprość funkcję albo zmień współczynniki.";
                    // Bez przygotowania na wyjściu.
                    prepared = null;
                    // Kończymy.
                    return false;
                }

                // Dodajemy biegun z numerem, krotnością i współczynnikami.
                poles.Add(new ApproximatePole(poles.Count + 1, value, factor.Power, coefficients, exact));
            }
        }

        // Oryginał przybliżony.
        original = new ApproximateOriginal(prepared.Impulses, prepared.Constant, [.. poles]);
        // Udało się.
        return true;
    }

    // The real roots descending, then the complex pairs, each with the upper member first (docs/MATH.md §12.7).
    private static IEnumerable<Complex> Ordered(ImmutableArray<Complex> roots)
    {
        // Najpierw pierwiastki rzeczywiste malejąco.
        foreach (Complex root in roots.Where(root => root.Imaginary == 0).OrderByDescending(root => root.Real))
        {
            // Pierwiastek rzeczywisty.
            yield return root;
        }

        // Potem pary zespolone, górny pierwiastek pierwszy.
        foreach (Complex root in roots.Where(root => root.Imaginary > 0).OrderByDescending(root => root.Real).ThenBy(root => root.Imaginary))
        {
            // Pierwiastek z dodatnią częścią urojoną.
            yield return root;
            // Jego sprzężenie.
            yield return Complex.Conjugate(root);
        }
    }

    // P(p), P′(p), P″(p)/2!, …: each division by (s − p) gives the next Taylor coefficient as its remainder.
    private static Complex[] Taylor(UnivariatePolynomial polynomial, Complex point, int count)
    {
        // Współczynniki wielomianu jako liczby zespolone.
        Complex[] current = [.. polynomial.Coefficients.Select(c => new Complex(c.ToDouble(), 0))];
        // Wyrazy szeregu.
        var result = new Complex[count];
        // Kolejne wyrazy, dopóki wielomian się nie skończy.
        for (int k = 0; k < count && current.Length > 0; k++)
        {
            // Iloraz z dzielenia przez (s − p).
            var quotient = new Complex[current.Length - 1];
            // Schemat Hornera: wartość w punkcie.
            Complex value = current[0];
            // Przez wszystkie współczynniki.
            for (int i = 1; i < current.Length; i++)
            {
                // Kolejny współczynnik ilorazu.
                quotient[i - 1] = value;
                // Krok schematu Hornera.
                value = (value * point) + current[i];
            }

            // Wartość to kolejny wyraz szeregu.
            result[k] = value;
            // Dalej dzielimy iloraz.
            current = quotient;
        }

        // Zwracamy wyrazy.
        return result;
    }

    // Krok z biegunami przybliżonymi i wzorem ogólnym.
    private static SolutionStep PolesStep(int number, PreparedInverse prepared, ApproximateOriginal original)
    {
        // Czynniki bez dokładnego rozkładu.
        List<string> factors = [.. prepared.Denominator.Factors.Where(factor => !factor.IsExact).Select(factor => UnicodeFormatter.Format(Poly(factor.Polynomial)))];
        // Opis: który czynnik nie rozkłada się dokładnie.
        string which = factors.Count == 1
            ? $"Czynnik {factors[0]} nie ma pierwiastków wymiernych i nie rozkłada się na czynniki o współczynnikach wymiernych, więc jego pierwiastki"
            : $"Czynniki {string.Join(", ", factors)} nie mają pierwiastków wymiernych i nie rozkładają się na czynniki o współczynnikach wymiernych, więc ich pierwiastki";
        // Lista biegunów jako tekst.
        string list = string.Join("; ", original.Poles.Select(pole => $"s{ApproximateDisplay.Subscript(pole.Index)} = {UnicodeFormatter.Format(ApproximateDisplay.Pole(pole))}, n{ApproximateDisplay.Subscript(pole.Index)} = {pole.Multiplicity}"));
        // Opis metody liczenia biegunów.
        string text = which + " liczymy numerycznie (metoda Aberth–Ehrlicha, obliczenia w pełnej precyzji). " + Marker + " Bieguny: " + list
            + ". Oryginał to suma residuów funkcji F(s)·e^(st) we wszystkich biegunach"
            + (prepared.Constant == BigRational.One ? "." : $"; stała {UnicodeFormatter.Format(MathNode.FromNumber(prepared.Constant))} stoi przed ℒ⁻¹.");
        // Ułamek N(s)/D(s).
        MathNode fraction = new MathNode.Fraction(Poly(prepared.Numerator), prepared.Denominator.ToMathNode(Symbol.S));
        // Zapis ℒ⁻¹ ze stałą albo bez.
        MathNode inverse = prepared.Constant == BigRational.One
            ? MathNode.RowOf(new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction))
            : MathNode.ProductOf(MathNode.FromNumber(prepared.Constant), new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction));
        // Wzory kroku.
        List<MathNode> formulas =
        [
            MathNode.EquationOf(Name("f", T), inverse),
            MathNode.EquationOf(Name("f", T), MathNode.RowOf(new MathNode.Text("Σₖ Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text(" dla s = sₖ"))),
            .. original.Poles.Select(pole => MathNode.EquationOf(PoleName(pole.Index), ApproximateDisplay.Pole(pole))),
        ];
        // Krok z biegunami.
        return Step(number, "Bieguny (wartości przybliżone)", "laplace.approximate.poles", text, [.. formulas]);
    }

    // Krok z residuum w jednym biegunie przybliżonym.
    private static SolutionStep PoleStep(int number, ApproximatePole pole, UnivariatePolynomial numerator, UnivariatePolynomial derivative, double scale)
    {
        // Nazwa bieguna.
        string name = $"s{ApproximateDisplay.Subscript(pole.Index)}";
        // Wartość bieguna jako tekst.
        string value = UnicodeFormatter.Format(ApproximateDisplay.Pole(pole));
        // Tytuł kroku.
        string title = $"Residuum w {name} = {value}";
        // Zapis Res[F(s)e^(st)].
        MathNode head = MathNode.RowOf(new MathNode.Text("Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text($" dla s = {name}"));
        // Biegun.
        Complex p = pole.Value;
        // Wynik w postaci rzeczywistej.
        MathNode written = Sum(ApproximateOriginal.TermsOf(pole, 1, scale));
        // Biegun sprzężony: residuum sprzężone z poprzednim.
        if (p.Imaginary < 0)
        {
            // Krok dla bieguna sprzężonego.
            return Step(number, title, "laplace.approximate.conjugate",
                $"Biegun {name} = {value} jest sprzężony z poprzednim, więc jego residuum jest liczbą sprzężoną do poprzedniego i para daje razem 2·Re (policzone wyżej). {Marker}",
                MathNode.EquationOf(head, ComplexResidue(pole)));
        }

        // Wzory kroku.
        List<MathNode> formulas = [];
        // Opis kroku.
        string text;
        // Reguła kroku.
        string rule;
        // Biegun pojedynczy: Res = N(p)/D′(p)·e^(pt).
        if (pole.Multiplicity == 1)
        {
            // Licznik w biegunie.
            Complex top = numerator.Evaluate(p);
            // Pochodna mianownika w biegunie.
            Complex bottom = derivative.Evaluate(p);
            // Wzór ogólny.
            MathNode symbolic = MathNode.ProductOf(new MathNode.Fraction(Name("N", PoleName(pole.Index)), MathNode.RowOf(new MathNode.Derivative(new MathNode.Symbol("D"), 1, DerivativeNotation.Prime, "s"), new MathNode.Group(PoleName(pole.Index)))),
                new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(PoleName(pole.Index), T)));
            // Wzór z podstawionymi liczbami.
            MathNode substituted = p.Imaginary == 0
                ? Product(new MathNode.Fraction(ApproximateDisplay.Number(top.Real), ApproximateDisplay.Number(bottom.Real)), ApproximateDisplay.Exponential(p.Real))
                : MathNode.ProductOf(new MathNode.Fraction(ApproximateDisplay.Complex(top), ApproximateDisplay.Complex(bottom)), ApproximateDisplay.ComplexExponential(p));
            // Wzór: ogólny = podstawiony = wynik.
            formulas.Add(MathNode.EquationOf(head, symbolic, substituted, p.Imaginary == 0 ? written : ComplexResidue(pole)));
            // Reguła bieguna pojedynczego.
            rule = "laplace.approximate.residue";
            // Opis bieguna pojedynczego.
            text = $"Biegun pojedynczy {name} = {value}: Res = N({name})/D′({name})·e^({name}t), gdzie N(s) = {UnicodeFormatter.Format(Poly(numerator))}, a D′(s) = {UnicodeFormatter.Format(Poly(derivative))} to pochodna mianownika. "
                + $"Podstawiamy {name} w pełnej precyzji. {Marker}";
        }
        // Biegun wielokrotny.
        else
        {
            // Rząd pochodnej.
            int order = pole.Multiplicity - 1;
            // 1/(n − 1)!.
            MathNode before = new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Text($"{order}!"));
            // (s − p)ⁿF(s)e^(st).
            MathNode inside = MathNode.ProductOf(new MathNode.Power(new MathNode.Group(MathNode.SumOf(MathNode.Plus(S), MathNode.Minus(PoleName(pole.Index)))), new MathNode.Number(pole.Multiplicity)), Name("F", S), Exponential(S));
            // Znak pochodnej.
            MathNode derivativeSign = new MathNode.Text(order == 1 ? "d/ds" : $"d{ApproximateDisplay.Superscript(order)}/ds{ApproximateDisplay.Superscript(order)}");
            // Wzór ogólny i wynik.
            formulas.Add(MathNode.EquationOf(head, MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(derivativeSign, new MathNode.Group(inside)), S, PoleName(pole.Index))),
                p.Imaginary == 0 ? written : ComplexResidue(pole)));
            // Reguła bieguna wielokrotnego.
            rule = "laplace.approximate.multiple";
            // Opis bieguna wielokrotnego.
            text = $"Biegun {pole.Multiplicity}-krotny {name} = {value}: Res = 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − {name})ⁿF(s)e^(st)] z n = {pole.Multiplicity}. "
                + $"Pochodne liczymy numerycznie z szeregów Taylora wokół {name}: (s − {name})ⁿF(s) = Σ gⱼ(s − {name})ʲ i e^(st) = e^({name}t)·Σ tᵐ(s − {name})ᵐ/m!, "
                + $"więc Res = e^({name}t)·Σ gₙ₋₁₋ₘ·tᵐ/m!. {Marker}";
        }

        // Górny biegun pary: dopisujemy postać rzeczywistą.
        if (p.Imaginary > 0)
        {
            // Wzór 2·Re[…] = wynik.
            formulas.Add(MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("2·Re"), new MathNode.Group(ComplexResidue(pole))), written));
            // Dopisek o parze sprzężonej.
            text += $" Para sprzężona daje K·e^({name}t) + K̄·e^({name}̄t) = 2·Re[K·e^({name}t)] = e^(σt)(2·Re K·cos ωt − 2·Im K·sin ωt), czyli postać rzeczywistą (D28).";
        }

        // Krok z residuum.
        return Step(number, title, rule, text, [.. formulas]);
    }

    // Σ cₘ·tᵐ·e^((σ + jω)t) with the complex coefficients, powers of t descending.
    private static MathNode ComplexResidue(ApproximatePole pole)
    {
        // Składniki sumy.
        List<MathNode.SumTerm> terms = [];
        // Od najwyższej potęgi t.
        for (int m = pole.Coefficients.Length - 1; m >= 0; m--)
        {
            // cₘ·tᵐ·e^(pt).
            terms.Add(MathNode.Plus(MathNode.ProductOf([new MathNode.Group(ApproximateDisplay.Complex(pole.Coefficients[m])), .. ApproximateDisplay.PowerOfT(m), ApproximateDisplay.ComplexExponential(pole.Value)])));
        }

        // Suma składników.
        return ApproximateDisplay.Sum(terms);
    }

    // Uwagi do rozwiązania przybliżonego.
    private static IEnumerable<string> Notes(ApproximateOriginal original, PreparedInverse prepared)
    {
        // Uwaga o zaokrągleniu.
        yield return $"{Marker[..^1]}: tak zapisujemy bieguny i współczynniki; obliczenia i sprawdzenia idą w pełnej precyzji liczb zmiennoprzecinkowych (około 16 cyfr).";
        // Uwaga o wzorach Cardana i Ferrariego.
        yield return "Wielomiany stopnia 3 i 4 mają wzory na pierwiastki (Cardana, Ferrariego), ale dają one długie wyrażenia z pierwiastkami trzeciego stopnia; od stopnia 5 takich wzorów w ogólności nie ma (twierdzenie Abela–Ruffiniego). Dlatego bieguny liczymy numerycznie.";
        // Są bieguny pojedyncze.
        if (original.Poles.Any(pole => pole.Multiplicity == 1))
        {
            // Uwaga o wzorze N/D′.
            yield return "Dla bieguna pojedynczego Res = N(sₖ)/D′(sₖ)·e^(sₖt) to ten sam wzór co lim (s − sₖ)F(s)e^(st): z D(s) = (s − sₖ)Q(s) wynika D′(sₖ) = Q(sₖ).";
        }

        // Jest stała przed ułamkiem.
        if (prepared.Constant != BigRational.One)
        {
            // Uwaga o stałej.
            yield return "Stałą sprzed ℒ⁻¹ mnożymy dopiero sumę residuów.";
        }
    }

    // Sprawdzenie symulacją odpowiedzi impulsowej (pomijane, gdy symulacja niewiarygodna).
    private static (SolutionStep Step, bool Agrees)? SimulationCheck(int number, PreparedInverse prepared, UnivariatePolynomial denominator, ApproximateOriginal original)
    {
        // Część właściwa F(s) ze stałą.
        RationalFunction proper = RationalFunction.FromPolynomial((prepared.Numerator * prepared.Constant).ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(denominator.ToPolynomial(Symbol.S));
        // Symulacja odpowiedzi impulsowej.
        StepResponse simulation = StepResponse.Impulse(proper);
        // Najszybsza skala czasu (największy moduł bieguna).
        double fastest = original.Poles.Max(pole => pole.Value.Magnitude);
        // Symulacja z błędem, za krótka albo z za dużym krokiem: nie sprawdzamy.
        if (simulation.Message is not null || simulation.Times.Length < 2 || simulation.Step * Math.Max(fastest, 1e-6) > TrustedStep)
        {
            // Bez kroku sprawdzenia.
            return null;
        }

        // Największa różnica względna.
        double difference = Difference(original, simulation);
        // Zgodne, gdy mniejsza od tolerancji.
        bool agrees = difference < SimulationTolerance;
        // Opis, co symulujemy.
        string part = prepared.Impulses.IsZero ? "F(s)" : "części właściwej F(s) (bez impulsów)";
        // Opis kroku sprawdzenia.
        string text = $"Odpowiedź impulsową {part} symulujemy metodą RK4 (krok h = {ApproximateDisplay.Text(simulation.Step)}, do t = {ApproximateDisplay.Text(simulation.Times[^1])}, {simulation.Times.Length} punktów"
            + (simulation.Diverged ? ", przerwana po przekroczeniu 1000" : string.Empty) + $") i porównujemy z wynikiem w tych samych chwilach: największa różnica względna {ApproximateDisplay.Scientific(difference)} < 10⁻⁶. {Marker}";
        // Krok sprawdzenia i wynik.
        return (SolutionBlocks.Check(number, "symulacja numeryczna", "symulacją numeryczną", agrees, text), agrees);
    }

    // max |f(tᵢ) − yᵢ| / max(1, max |yᵢ|): relative to the size of the response, so that a growing one is measured fairly.
    private static double Difference(ApproximateOriginal original, StepResponse simulation)
    {
        // Największa wartość odpowiedzi (co najmniej 1).
        double largest = Math.Max(1, simulation.Values.Max(value => Math.Abs(value)));
        // Największa różnica.
        double worst = 0;
        // Dla każdej chwili symulacji.
        for (int i = 0; i < simulation.Times.Length; i++)
        {
            // Różnica wyniku i symulacji.
            worst = Math.Max(worst, Math.Abs(original.Evaluate(simulation.Times[i]) - simulation.Values[i]));
        }

        // Różnica względna.
        return worst / largest;
    }

    // Sprawdzenie: transformata wyniku w trzech punktach s na prawo od biegunów.
    private static (SolutionStep Step, bool Agrees) PointCheck(int number, RationalFunction function, PreparedInverse prepared, ApproximateOriginal original)
    {
        // Licznik F(s).
        UnivariatePolynomial top = UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        // Mianownik F(s).
        UnivariatePolynomial bottom = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        // Najbardziej prawa część rzeczywista bieguna (co najmniej 0).
        double right = Math.Max(0, original.Poles.Max(pole => pole.Value.Real));
        // Największa różnica.
        double worst = 0;
        // Punkty do opisu.
        List<string> points = [];
        // Trzy punkty.
        for (int k = 1; k <= 3; k++)
        {
            // Punkt s na prawo od biegunów.
            var s = new Complex(Math.Round(right) + k, 0);
            // Wartość F(s) z wzoru.
            Complex exact = top.Evaluate(s) / bottom.Evaluate(s);
            // Wartość transformaty wyniku (z częścią całkowitą).
            Complex fromResult = prepared.WholePart.Evaluate(s) + original.Transform(s);
            // Różnica względna.
            worst = Math.Max(worst, (exact - fromResult).Magnitude / Math.Max(1, exact.Magnitude));
            // Zapisujemy punkt.
            points.Add(ApproximateDisplay.Text(s.Real));
        }

        // Zgodne, gdy różnica mniejsza od tolerancji.
        bool agrees = worst < PointTolerance;
        // Opis kroku sprawdzenia.
        string text = $"Liczymy ℒ[f(t)] = {(prepared.WholePart.IsZero ? string.Empty : "W(s) + ")}K·Σ cₘ·m!/(s − sₖ)^(m+1) z wyniku w punktach s = {string.Join(", ", points)} i porównujemy z F(s): "
            + $"największa różnica względna {ApproximateDisplay.Scientific(worst)} < 10⁻⁹. {Marker}";
        // Krok sprawdzenia i wynik.
        return (SolutionBlocks.Check(number, "transformata wyniku w punktach", "wartościami F(s)", agrees, text), agrees);
    }

    // Czy wartości są bliskie.
    private static bool Close(double value, double expected) => Math.Abs(value - expected) <= PointTolerance * Math.Max(1, Math.Abs(expected));

    // Szum zaokrągleń zamieniamy na zero.
    private static double Clean(double value, double scale) => Math.Abs(value) <= 1e-12 * Math.Max(scale, 1e-300) ? 0 : value;

    // Wartość stałej funkcji wymiernej.
    private static BigRational Constant(RationalFunction value) => value.Evaluate(ImmutableDictionary<Symbol, BigRational>.Empty);

    // Suma składników.
    private static MathNode Sum(IEnumerable<MathNode.SumTerm> terms) => ApproximateDisplay.Sum([.. terms]);

    // Iloczyn pierwszego wzoru i reszty.
    private static MathNode Product(MathNode first, IEnumerable<MathNode> rest)
    {
        // Lista czynników.
        List<MathNode> factors = [first, .. rest];
        // Jeden czynnik albo iloczyn.
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    // Symbol bieguna sₖ.
    private static MathNode PoleName(int index) => new MathNode.Symbol("s", index.ToString(System.Globalization.CultureInfo.InvariantCulture));

    // Wielomian jako wzór.
    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    // e^(st).
    private static MathNode Exponential(MathNode s) => new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(s, T));

    // Nazwa funkcji z argumentem.
    private static MathNode Name(string name, MathNode argument) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument));

    // Tekst jako opis kroku.
    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();

    // Ten sam krok z nowym numerem.
    private static SolutionStep Renumber(SolutionStep step, int number) =>
        new(number, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);

    // Krok rozwiązania.
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, Text(text), formulas);
}
