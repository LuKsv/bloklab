// Biblioteki: niezmienne tablice, atrybuty, BigInteger, algebra dokładna, residua, funkcje czasu, numeryka i kroki.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Residues;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The inverse transform by residues with e^(st) (docs/MATH.md §12.4, docs/STYL.md §1, LTR-011), the main method of the program:
/// the constant in front of ℒ⁻¹, the list of poles with multiplicities, f(t) = Σ Res[F(s)e^(st)], for a simple pole
/// lim (s − sₖ)F(s)e^(st) with the cancelled factor crossed out, the substitution and the result. Poles p ± q√d are computed in
/// Q(√d), a complex pair σ ± jω gives 2·Re of the residue at σ + jω. A multiple rational pole uses the derivative formula (shown in
/// detail from LTR-012); a multiple irrational or complex pole is not done here.
/// </summary>
// Odwrotna transformata metodą residuów: oryginał to suma residuów F(s)·e^(st) we wszystkich biegunach.
public static class ResidueInverse
{
    // Symbol s do wzorów.
    private static readonly MathNode S = new MathNode.Symbol("s");

    /// <summary>The poles with their residues and f(t) = W-impulses + K·Σ residues; false with a Polish message when the method cannot be used.</summary>
    // Liczy bieguny, ich residua i oryginał (bez kroków).
    public static bool TrySolve(RationalFunction function, [NotNullWhen(true)] out PreparedInverse? prepared, out ImmutableArray<ResiduePole> poles,
        [NotNullWhen(true)] out TimeExpr? original, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak biegunów.
        poles = [];
        // Na start brak oryginału.
        original = null;
        // Przygotowanie: część całkowita i rozkład mianownika.
        if (!InversePreparation.TryPrepare(function, out prepared, out message))
        {
            // Przygotowanie się nie udało.
            return false;
        }

        // Bez części ułamkowej zostają same impulsy.
        if (prepared.Numerator.IsZero)
        {
            // Oryginał to impulsy z części całkowitej.
            original = prepared.Impulses;
            // Udało się.
            return true;
        }

        // Rozkład mianownika na czynniki.
        ExactFactorization denominator = prepared.Denominator;
        // Bez dokładnego rozkładu nie znamy biegunów dokładnie.
        if (!denominator.IsExact)
        {
            // Komunikat: mianownik nie rozkłada się dokładnie.
            message = "Mianownik nie rozkłada się dokładnie na czynniki stopnia co najwyżej 2, więc bieguny są tylko przybliżone; dokładna metoda residuów nie działa.";
            // Bez przygotowania na wyjściu.
            prepared = null;
            // Kończymy bez wyniku.
            return false;
        }

        // Lista biegunów z residuami.
        var list = new List<ResiduePole>();
        // Numer następnego bieguna (s₁, s₂, …).
        int index = 1;
        // Dla każdego czynnika mianownika.
        foreach (ExactFactor factor in denominator.Factors)
        {
            // Wielokrotny trójmian nie jest liczony tą metodą.
            if (factor.Power > 1 && factor.Polynomial.Degree > 1)
            {
                // Komunikat: taka postać idzie przez tablicę.
                message = "Biegun wielokrotny niewymierny lub zespolony: ta postać jest liczona przez tablicę (t·sin, t·cos), nie wzorem residuów.";
                // Bez przygotowania na wyjściu.
                prepared = null;
                // Kończymy bez wyniku.
                return false;
            }

            // Iloczyn pozostałych czynników mianownika.
            UnivariatePolynomial others = denominator.Factors.Where(other => !ReferenceEquals(other, factor))
                .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
            // Funkcja bez tego czynnika: N(s)/reszta.
            var rest = new UnivariateRational(prepared.Numerator, others);
            // Dla każdego pierwiastka czynnika.
            for (int r = 0; r < factor.Roots.Length; r++)
            {
                // Biegun.
                ExactComplex pole = factor.Roots[r];
                // Współczynniki przy tᵐe^(pt) w residuum.
                ImmutableArray<ExactComplex> coefficients;
                // Czynnik liniowy (biegun rzeczywisty, może wielokrotny).
                if (factor.Polynomial.Degree == 1)
                {
                    // (n − 1)! do podzielenia pochodnej.
                    BigRational order = Factorial(factor.Power - 1);
                    // Pochodna rzędu n − 1 i granica w biegunie, każdy współczynnik dzielony przez (n − 1)!.
                    coefficients = [.. ResidueExpression.Of(rest).Derivative(factor.Power - 1).Limit(pole).Select(c => c * (BigRational.One / order))];
                }
                // Trójmian: para biegunów zespolonych albo niewymiernych.
                else
                {
                    // (s − p)·N/(Q·(s − p)(s − q)) = N/(Q·(s − q)) at s = p.
                    // Drugi pierwiastek trójmianu.
                    ExactComplex other = factor.Roots[1 - r];
                    // Residuum: N/(reszta·(p − q)) w biegunie p.
                    coefficients = [rest.Evaluate(pole) / (pole - other)];
                }

                // Dodajemy biegun z residuum i jego oryginałem.
                list.Add(new ResiduePole(index++, pole, factor.Power, coefficients, TimeOf(pole, coefficients)));
            }
        }

        // Zwracamy bieguny.
        poles = [.. list];
        // Stała przed ułamkiem.
        RationalFunction constant = ParamValue.Of(prepared.Constant);
        // Oryginał: impulsy + suma oryginałów biegunów razy stała.
        original = prepared.Impulses + list.Aggregate(TimeExpr.Zero, (sum, pole) => sum + pole.Original).Times(constant);
        // Udało się.
        return true;
    }

    /// <summary>
    /// The solution in the style of the classes; false with a Polish message when the method cannot be used or a check fails.
    /// A denominator that does not factor exactly (s³ + s + 1) gets the same method with numeric poles (<see cref="ApproximateInverse"/>).
    /// </summary>
    // Tłumaczy metodę residuów krok po kroku ze sprawdzeniami.
    public static bool TryExplain(RationalFunction function, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Na start brak rozwiązania.
        solution = null;
        // Mianownik bez dokładnego rozkładu: przechodzimy na metodę przybliżoną.
        if (InversePreparation.TryPrepare(function, out PreparedInverse? first, out _) && !first.Numerator.IsZero && !first.Denominator.IsExact)
        {
            // Rozwiązanie przybliżone (numeryczne bieguny).
            return ApproximateInverse.TryExplain(function, out solution, out message);
        }

        // Liczymy bieguny i oryginał; błąd przekazujemy dalej.
        if (!TrySolve(function, out PreparedInverse? prepared, out ImmutableArray<ResiduePole> poles, out TimeExpr? original, out message))
        {
            // Metoda się nie udała.
            return false;
        }

        // Krok 1: dane zadania.
        var steps = new List<SolutionStep> { SolutionBlocks.Data(1, "Szukamy oryginału: f(t) = ?", MathNode.EquationOf(Name("F", S), DisplayBuilder.FromRational(function))) };
        // Kroki przygotowania z nowymi numerami (bez ich pierwszego kroku).
        steps.AddRange(prepared.Steps.Skip(1).Select(step => Renumber(step, steps.Count + 1)));
        // Ułamek N(s)/D(s) w postaci iloczynowej.
        MathNode fraction = Fraction(prepared.Numerator, prepared.Denominator.Factors);
        // Stała przed ułamkiem jako wzór.
        MathNode constant = MathNode.FromNumber(prepared.Constant);
        // Kroki residuów tylko, gdy są bieguny.
        if (!poles.IsEmpty)
        {
            // Krok: lista biegunów i wzór ogólny.
            steps.Add(Step(steps.Count + 1, "Metoda residuów: bieguny", "laplace.residues.poles",
                "Zastosujemy metodę residuów: " + string.Join("; ", poles.Select(p => $"s{Sub(p.Index)} = {UnicodeFormatter.Format(Value(p.Value))}, n{Sub(p.Index)} = {p.Multiplicity}"))
                + ". Oryginał to suma residuów funkcji F(s)·e^(st) we wszystkich biegunach; stała " + UnicodeFormatter.Format(constant) + " stoi przed ℒ⁻¹.",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), MathNode.ProductOf(constant, new MathNode.Text("ℒ⁻¹"), new MathNode.Group(fraction))),
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), MathNode.RowOf(new MathNode.Text("Σₖ Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))), new MathNode.Text(" dla s = sₖ")))));
            // Dla każdego bieguna.
            foreach (ResiduePole pole in poles)
            {
                // Krok z residuum w tym biegunie.
                steps.Add(PoleStep(steps.Count + 1, pole, prepared));
            }

            // Krok: suma residuów.
            steps.Add(Step(steps.Count + 1, "Suma residuów", "laplace.residues.sum",
                "Dodajemy residua i mnożymy przez stałą sprzed ℒ⁻¹" + (prepared.Impulses.IsZero ? "." : "; dopisujemy impulsy z części całkowitej."),
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode())));
        }

        // Postać zwinięta wyniku (null, gdy nie ma czego zwijać).
        MathNode? folded = TimeFolding.Of(original);
        // Krok z wynikiem: postać rozwinięta i zwinięta.
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode()),
            folded is null ? null : MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), folded)));
        // Postać hiperboliczna domyślnie zgodna.
        bool hyperbolicAgrees = true;
        // Para biegunów niewymiernych: pokazujemy też postać z cosh i sinh.
        if (HyperbolicForm.HasIrrationalPair(original))
        {
            // Postać z funkcjami hiperbolicznymi.
            TimeExpr hyperbolic = HyperbolicForm.Of(original);
            // Sprawdzamy, że jej transformata daje F(s).
            hyperbolicAgrees = PropertyTransform.TryTransform(hyperbolic, out DelayedImage? hyperbolicImage) && hyperbolicImage.Delay.IsZero
                && Surds.Reduce(hyperbolicImage.Function - function).IsZero;
            // Krok z postacią hiperboliczną.
            steps.Add(Step(steps.Count + 1, "Postać z funkcjami hiperbolicznymi", "laplace.residues.hyperbolic",
                "Bieguny a ± b√d są niewymierne: wynik zostawiamy jako sumę wykładniczych (D28), a równoważnie c₁e^((a+b√d)t) + c₂e^((a−b√d)t) = e^(at)((c₁ + c₂)cosh(b√d·t) + (c₁ − c₂)sinh(b√d·t)).",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), hyperbolic.ToMathNode())));
            // Krok sprawdzenia postaci hiperbolicznej.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "postać z cosh i sinh", SolutionBlocks.Transform, hyperbolicAgrees,
                "Transformata postaci z cosh i sinh (T12, T11, T19, T18) jest równa F(s), więc obie postaci to ta sama funkcja."));
        }

        // Uwagi do wzorów, gdy są bieguny.
        if (!poles.IsEmpty)
        {
            // Krok z uwagami.
            steps.Add(SolutionBlocks.Notes(steps.Count + 1, Notes(poles)));
        }

        // Druga droga: ułamki proste i tablica.
        if (TableInverse.TryOf(function, out TimeExpr? second))
        {
            // Krok sprawdzenia drugą drogą.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "druga droga: ułamki proste i tablica", "wynikiem metody residuów", second == original,
                "Rozkładamy F(s) na ułamki proste, każdy z tablicy (T5, T6, T9, T10), i porównujemy z wynikiem residuów.",
                MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), second.ToMathNode())));
        }
        // Trzecie sprawdzenie: współczynniki z porównania współczynników.
        if (!prepared.Numerator.IsZero && CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out ImmutableArray<FractionPart>? parts))
        {
            // Krok sprawdzenia porównaniem współczynników.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "współczynniki metodą porównania", "residuami", CoefficientComparison.AgreesWithResidues(prepared, parts.Value),
                "Współczynniki rozkładu na ułamki proste liczymy drugi raz, porównując współczynniki przy potęgach s, i porównujemy z residuami."));
        }

        // Transformata wyniku musi dać F(s).
        bool transformAgrees = PropertyTransform.TryTransform(original, out DelayedImage? image) && image.Delay.IsZero && Surds.Reduce(image.Function - function).IsZero;
        // Krok sprawdzenia transformatą.
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "transformata wyniku", SolutionBlocks.Transform, transformAgrees,
            "Liczymy ℒ[f(t)] z tablicy i porównujemy z F(s).", MathNode.EquationOf(MathNode.RowOf(new MathNode.Text("ℒ"), new MathNode.Group(Name("f", new MathNode.Symbol("t")))), DisplayBuilder.FromRational(function))));
        // Wartości początkowa i końcowa z twierdzeń granicznych.
        ValueCheck values = LimitValues.Check(function, original);
        // Twierdzenie o wartości początkowej ma zastosowanie.
        if (values.Initial.Applicable == true)
        {
            // Krok sprawdzenia wartości początkowej.
            steps.Add(SolutionBlocks.Check(steps.Count + 1, "wartość początkowa", SolutionBlocks.InitialValueTheorem, values.Initial.Value == values.AtZero,
                $"Z wyniku f(0⁺) = {Text(values.AtZero)}; lim sF(s) dla s → ∞ = {Text(values.Initial.Value!)}."));
        }

        // Gdy któreś sprawdzenie nie przeszło (także werdykt „niezgodne”), nie pokazujemy wyniku.
        if (!transformAgrees || !hyperbolicAgrees || !values.Agrees || steps.Any(step => step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true))
        {
            // Komunikat o błędzie programu.
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            // Kończymy bez rozwiązania.
            return false;
        }

        // Gotowe rozwiązanie.
        solution = new Solution("Transformata odwrotna", "metoda residuów", steps, MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), original.ToMathNode()),
            verifiedBy: ["transformata wyniku", "twierdzenie o wartości początkowej"]);
        // Udało się.
        return true;
    }

    // Uwagi o wzorze na residuum zależnie od krotności biegunów.
    private static IEnumerable<string> Notes(ImmutableArray<ResiduePole> poles)
    {
        // Są bieguny pojedyncze.
        if (poles.Any(pole => pole.Multiplicity == 1))
        {
            // Uwaga dla bieguna pojedynczego.
            yield return "Dla bieguna pojedynczego (n = 1) czynnik 1/(n−1)! = 1/0! = 1, więc wzór to sama granica bez pochodnej.";
        }

        // Są bieguny podwójne.
        if (poles.Any(pole => pole.Multiplicity == 2))
        {
            // Uwaga dla bieguna podwójnego.
            yield return "Dla bieguna podwójnego (n = 2) 1/(n−1)! = 1/1! = 1: wystarczy jedna pochodna.";
        }

        // Są bieguny co najmniej potrójne.
        if (poles.Any(pole => pole.Multiplicity > 2))
        {
            // Uwaga dla bieguna n-krotnego.
            yield return "Dla bieguna n-krotnego z n ≥ 3 pochodną rzędu n − 1 dzielimy przez (n − 1)!.";
        }

        // Uwaga o stałej.
        yield return "Stałą sprzed ℒ⁻¹ mnożymy dopiero sumę residuów.";
    }

    // Krok z residuum w jednym biegunie.
    private static SolutionStep PoleStep(int number, ResiduePole pole, PreparedInverse prepared)
    {
        // Nazwa bieguna s₁, s₂, …
        string name = $"s{Sub(pole.Index)}";
        // Wartość bieguna jako wzór.
        MathNode value = Value(pole.Value);
        // Zapis Res[F(s)e^(st)].
        MathNode residue = MathNode.RowOf(new MathNode.Text("Res"), new MathNode.Group(MathNode.ProductOf(Name("F", S), Exponential(S))));
        // Czynnik s − p.
        MathNode linear = Linear(pole.Value);
        // Biegun z ujemną częścią urojoną to sprzężony do poprzedniego.
        bool conjugate = pole.Value.Imaginary.Sign < 0;
        // Wzór granicy.
        MathNode limit;
        // Opis kroku.
        string text;
        // Biegun pojedynczy.
        if (pole.Multiplicity == 1)
        {
            // Przekreślony czynnik (s − p) i reszta funkcji.
            MathNode crossed = MathNode.ProductOf(new MathNode.Cancel(new MathNode.Group(linear)), new MathNode.Group(Fraction(prepared.Numerator, prepared.Denominator.Factors, pole.Value)));
            // Granica w biegunie.
            limit = new MathNode.Limit(MathNode.ProductOf(crossed, Exponential(S)), S, value);
            // Opis bieguna pojedynczego.
            text = $"Biegun pojedynczy {name} = {UnicodeFormatter.Format(value)}: mnożymy F(s)·e^(st) przez (s − {name}), skracamy ten czynnik (przekreślony) i podstawiamy s = {name}.";
        }
        // Biegun wielokrotny.
        else
        {
            // Osobny krok z pochodnymi.
            return MultipleStep(number, pole, prepared, residue, linear);
        }

        // Nagłówek: Res dla s = sₖ.
        MathNode head = MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}"));
        // Biegun rzeczywisty.
        if (pole.Value.IsReal)
        {
            // Krok z granicą i oryginałem.
            return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.pole", text,
                MathNode.EquationOf(head, limit, pole.Original.ToMathNode()));
        }

        // K·e^(s₁t) with a complex K; the pair gives K·e^(s₁t) + K̄·e^(s̄₁t) = 2·Re[K·e^(s₁t)].
        // Residuum K (liczba zespolona).
        ExactComplex k = pole.Coefficients[0];
        // e^(sₖt).
        MathNode exponential = new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(new MathNode.Group(value), new MathNode.Symbol("t")));
        // K·e^(sₖt).
        MathNode residueValue = MathNode.ProductOf(new MathNode.Group(ExactDisplay.FromComplex(k)), exponential);
        // Biegun sprzężony.
        if (conjugate)
        {
            // Dopisek o liczbie sprzężonej.
            text += " Residuum w biegunie sprzężonym jest liczbą sprzężoną do poprzedniego, więc razem dają 2·Re[K·e^(s₁t)] (policzone wyżej).";
            // Krok dla bieguna sprzężonego.
            return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.conjugate", text, MathNode.EquationOf(head, limit, residueValue));
        }

        // Dopisek o postaci rzeczywistej pary.
        text += $" Residuum jest liczbą zespoloną K = {UnicodeFormatter.Format(ExactDisplay.FromComplex(k))}. Para sprzężona daje K·e^({name}t) + K̄·e^({name}̄t) = 2·Re[K·e^({name}t)]"
            + " = e^(σt)(2·Re K·cos ωt − 2·Im K·sin ωt), czyli postać rzeczywistą (D28).";
        // 2·Re[K·e^(sₖt)].
        MathNode twice = MathNode.RowOf(new MathNode.Text("2·Re"), new MathNode.Group(residueValue));
        // Krok dla bieguna zespolonego.
        return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.complex", text,
            MathNode.EquationOf(head, limit, residueValue),
            MathNode.EquationOf(twice, pole.Original.ToMathNode()));
    }

    // 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − p)ⁿF(s)e^(st)]: the crossed-out factor, every derivative by the quotient rule and the product
    // rule with d/ds e^(st) = t·e^(st), the terms that vanish at s = p and the substitution.
    private static SolutionStep MultipleStep(int number, ResiduePole pole, PreparedInverse prepared, MathNode residue, MathNode linear)
    {
        // Nazwa bieguna.
        string name = $"s{Sub(pole.Index)}";
        // Wartość bieguna jako wzór.
        MathNode value = Value(pole.Value);
        // Rząd pochodnej n − 1.
        int order = pole.Multiplicity - 1;
        // Czynnik mianownika z tym biegunem.
        ExactFactor factor = prepared.Denominator.Factors.First(f => f.Roots.Contains(pole.Value));
        // Iloczyn pozostałych czynników.
        UnivariatePolynomial others = prepared.Denominator.Factors.Where(other => !ReferenceEquals(other, factor))
            .Aggregate(UnivariatePolynomial.FromCoefficients([BigRational.One]), (acc, other) => acc * other.Polynomial.Pow(other.Power));
        // Funkcja bez tego czynnika.
        var rest = new UnivariateRational(prepared.Numerator, others);
        // (s − p)ⁿ.
        MathNode power = new MathNode.Power(new MathNode.Group(linear), new MathNode.Number(pole.Multiplicity));
        // Przekreślony czynnik i reszta funkcji.
        MathNode crossed = MathNode.ProductOf(new MathNode.Cancel(power), new MathNode.Group(Fraction(prepared.Numerator, prepared.Denominator.Factors, pole.Value)), Exponential(S));
        // 1/(n − 1)! przed granicą.
        MathNode before = new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Text($"{order}!"));
        // Wzory kroku.
        var formulas = new List<MathNode>
        {
            // Wzór ogólny residuum i po skróceniu.
            MathNode.EquationOf(MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}")),
                MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(Derivative(order), new MathNode.Group(crossed)), S, value)),
                MathNode.ProductOf(before, new MathNode.Limit(MathNode.RowOf(Derivative(order), new MathNode.Group(ResidueExpression.Of(rest).ToMathNode())), S, value))),
        };
        // Wyrażenie przed różniczkowaniem.
        ResidueExpression current = ResidueExpression.Of(rest);
        // Kolejne pochodne.
        for (int k = 1; k <= order; k++)
        {
            // Jedna pochodna z rozpisaniem.
            ResidueDerivativeStep step = current.DerivativeStep();
            // Wzór: pochodna = rozpisanie = wynik.
            formulas.Add(MathNode.EquationOf(
                MathNode.RowOf(Derivative(1), new MathNode.Group(current.ToMathNode())),
                Written(step),
                step.Result.ToMathNode()));
            // Następna pochodna liczona od wyniku.
            current = step.Result;
        }

        // Granice współczynników w biegunie.
        ImmutableArray<ExactComplex> limits = current.Limit(pole.Value);
        // Składniki, które w granicy znikają.
        int[] vanishing = [.. Enumerable.Range(0, limits.Length).Where(m => limits[m].IsZero)];
        // Wynik: residuum jako funkcja czasu.
        formulas.Add(MathNode.EquationOf(MathNode.RowOf(residue, new MathNode.Text($" dla s = {name}")), pole.Original.ToMathNode()));
        // Opis kroku z wzorami pochodnych.
        string text = $"Biegun {pole.Multiplicity}-krotny {name} = {UnicodeFormatter.Format(value)}: Res = 1/(n−1)!·lim dⁿ⁻¹/dsⁿ⁻¹[(s − {name})ⁿF(s)e^(st)] z n = {pole.Multiplicity}. "
            + $"Czynnik (s − {name}){Sup(pole.Multiplicity)} skracamy (przekreślony), potem różniczkujemy {(order == 1 ? "jeden raz" : $"{order} razy")} względem s: "
            + "wzór na pochodną ilorazu (f/g)′ = (f′g − fg′)/g² i iloczynu, d/ds e^(st) = t·e^(st) (t jest tu stałą)."
            + (vanishing.Length == 0 ? string.Empty : " W granicy s → " + name + " znikają składniki z " + string.Join(", ", vanishing.Select(m => m == 0 ? "t⁰" : m == 1 ? "t" : "t" + Sup(m))) + " (ich licznik jest równy 0).")
            + (order == 1 ? " Tu 1/(n−1)! = 1/1! = 1." : $" Na końcu dzielimy przez {order}! = {Factorial(order)}.");
        // Krok z residuum w biegunie wielokrotnym.
        return Step(number, $"Residuum w {name} = {UnicodeFormatter.Format(value)}", "laplace.residues.multiple", text, [.. formulas]);
    }

    // [(f′g − fg′)/g² + (f/g)·t]e^(st) for every coefficient, with the parts of the quotient rule unexpanded.
    private static MathNode Written(ResidueDerivativeStep step)
    {
        // Składniki rozpisanej pochodnej.
        var terms = new List<MathNode.SumTerm>();
        // Dla każdego współczynnika przy tᵏ.
        for (int k = 0; k < step.QuotientRules.Length; k++)
        {
            // Pochodna ilorazu dla tego współczynnika.
            DerivativeStep rule = step.QuotientRules[k];
            // Zerowy licznik pomijamy.
            if (rule.Numerator.IsZero)
            {
                // Dalej.
                continue;
            }

            // f·g′ do odjęcia.
            MathNode subtracted = MathNode.ProductOf(Grouped(rule.Numerator), Grouped(rule.DenominatorDerivative));
            // Licznik: f′g − fg′ (albo sama część, gdy druga zerowa).
            MathNode top = rule.DenominatorDerivative.IsZero
                ? Poly(rule.NumeratorDerivative)
                : rule.NumeratorDerivative.IsZero
                    ? MathNode.SumOf(MathNode.Minus(subtracted))
                    : MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Grouped(rule.NumeratorDerivative), Grouped(rule.Denominator))), MathNode.Minus(subtracted));
            // Iloraz: przez g albo przez g².
            MathNode quotient = rule.DenominatorDerivative.IsZero
                ? new MathNode.Fraction(top, Poly(rule.Denominator))
                : new MathNode.Fraction(top, new MathNode.Power(Grouped(rule.Denominator), new MathNode.Number(2)));
            // Składnik z pochodnej ilorazu razy tᵏ.
            terms.Add(MathNode.Plus(Times(quotient, k)));
            // Składnik z pochodnej e^(st) razy tᵏ⁺¹.
            terms.Add(MathNode.Plus(Times(new MathNode.Fraction(Poly(rule.Numerator), Poly(rule.Denominator)), k + 1)));
        }

        // Suma składników razy e^(st).
        return MathNode.ProductOf(new MathNode.Group(new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms))), Exponential(S));
    }

    // Mnoży wzór przez tᵏ (bez mnożenia dla k = 0).
    private static MathNode Times(MathNode node, int power) => power == 0 ? node
        : MathNode.ProductOf(node, power == 1 ? new MathNode.Symbol("t") : new MathNode.Power(new MathNode.Symbol("t"), new MathNode.Number(power)));

    // Wielomian jako wzór.
    private static MathNode Poly(UnivariatePolynomial polynomial) => DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S));

    // Wielomian w nawiasie, gdy ma więcej niż jeden wyraz.
    private static MathNode Grouped(UnivariatePolynomial polynomial) => polynomial.Degree >= 1 && polynomial.Coefficients.Skip(1).Any(c => !c.IsZero)
        ? new MathNode.Group(Poly(polynomial))
        : Poly(polynomial);

    // Znak pochodnej d/ds albo dⁿ/dsⁿ.
    private static MathNode Derivative(int order) => new MathNode.Text(order == 1 ? "d/ds" : $"d{Sup(order)}/ds{Sup(order)}");

    // Σ cₘtᵐe^(pt) for a real pole; 2·Re[Σ cₘtᵐe^((σ+jω)t)] for σ + jω with ω > 0; nothing for σ − jω.
    private static TimeExpr TimeOf(ExactComplex pole, ImmutableArray<ExactComplex> coefficients)
    {
        // Składniki oryginału.
        var terms = new List<TimeExprTerm>();
        // Dla każdego współczynnika.
        for (int m = 0; m < coefficients.Length; m++)
        {
            // Współczynnik.
            ExactComplex c = coefficients[m];
            // Biegun rzeczywisty.
            if (pole.IsReal)
            {
                // cₘ·tᵐ·e^(pt).
                terms.Add(new TimeWave(Number(c.Real), m, Number(pole.Real)));
            }
            // Biegun z dodatnią częścią urojoną (sprzężony pomijamy, bo jest w parze).
            else if (pole.Imaginary.Sign > 0)
            {
                // Liczba 2.
                RationalFunction two = ParamValue.Of(new BigRational(2));
                // 2·Re c · tᵐ · e^(σt) · cos ωt.
                terms.Add(new TimeWave(two * Number(c.Real), m, Number(pole.Real), WaveShape.Cosine, Number(pole.Imaginary)));
                // −2·Im c · tᵐ · e^(σt) · sin ωt.
                terms.Add(new TimeWave(-(two * Number(c.Imaginary)), m, Number(pole.Real), WaveShape.Sine, Number(pole.Imaginary)));
            }
        }

        // Oryginał bieguna.
        return TimeExpr.Of(terms);
    }

    // Liczba z pierwiastkiem jako funkcja wymierna z pierwiastkiem.
    private static RationalFunction Number(QuadraticSurd value) => Surds.Reduce(value.IsRational
        ? ParamValue.Of(value.Rational)
        : ParamValue.Of(value.Rational) + (ParamValue.Of(value.Irrational) * Surds.Sqrt(new BigRational(value.Radicand))));

    // Silnia n.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (acc, i) => acc * i));

    // Biegun jako wzór (rzeczywisty albo zespolony).
    private static MathNode Value(ExactComplex value) => value.IsReal ? ExactDisplay.FromSurd(value.Real) : ExactDisplay.FromComplex(value);

    // s − p: a polynomial for a rational p, s − (p) otherwise.
    private static MathNode Linear(ExactComplex pole) => pole.IsReal && pole.Real.IsRational
        ? DisplayBuilder.FromPolynomial(UnivariatePolynomial.FromCoefficients([BigRational.One, -pole.Real.Rational]).ToPolynomial(Symbol.S))
        : MathNode.SumOf(MathNode.Plus(S), MathNode.Minus(new MathNode.Group(Value(pole))));

    // N(s)/(factors); the factor of the pole (for a quadratic its part s − p) crossed out.
    private static MathNode Fraction(UnivariatePolynomial numerator, ImmutableArray<ExactFactor> factors, ExactComplex? crossed = null)
    {
        // Czynniki mianownika jako wzory.
        var parts = new List<MathNode>();
        // Dla każdego czynnika.
        foreach (ExactFactor factor in factors)
        {
            // Czy czynnik zawiera przekreślany biegun.
            bool hasPole = crossed is { } p && factor.Roots.Contains(p);
            // Wzór czynnika.
            MathNode node;
            // Trójmian z biegunem: rozbijamy na (s − p)(s − q).
            if (hasPole && factor.Polynomial.Degree == 2)
            {
                // Drugi pierwiastek.
                ExactComplex other = factor.Roots.First(root => root != crossed!.Value);
                // Przekreślone (s − p) razy (s − q).
                node = MathNode.ProductOf(new MathNode.Cancel(new MathNode.Group(Linear(crossed!.Value))), new MathNode.Group(Linear(other)));
            }
            // Pozostałe czynniki.
            else
            {
                // Wzór czynnika.
                MathNode inner = DisplayBuilder.FromPolynomial(factor.Polynomial.ToPolynomial(Symbol.S));
                // Samo s bez nawiasu.
                bool bare = factor.Polynomial.Degree == 1 && factor.Polynomial.Coefficients[1].IsZero;
                // Nawias, gdy trzeba.
                node = bare ? inner : new MathNode.Group(inner);
                // Potęga czynnika.
                node = factor.Power == 1 ? node : new MathNode.Power(node, new MathNode.Number(factor.Power));
                // Czynnik z biegunem przekreślamy.
                if (hasPole)
                {
                    // Przekreślenie.
                    node = new MathNode.Cancel(node);
                }
            }

            // Dodajemy czynnik.
            parts.Add(node);
        }

        // Mianownik: jeden czynnik albo iloczyn.
        MathNode bottom = parts.Count == 1 ? parts[0] : MathNode.ProductOf(parts);
        // Licznik nad mianownikiem.
        return new MathNode.Fraction(DisplayBuilder.FromPolynomial(numerator.ToPolynomial(Symbol.S)), bottom);
    }

    // e^(st).
    private static MathNode Exponential(MathNode s) => new MathNode.Power(new MathNode.Symbol("e"), MathNode.ProductOf(s, new MathNode.Symbol("t")));

    // Nazwa funkcji z argumentem, np. f(t).
    private static MathNode Name(string name, MathNode argument) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument));

    // Wartość jako tekst.
    private static string Text(RationalFunction value) => TextFormatter.Format(Surds.Rewrite(DisplayBuilder.FromRational(value)));

    // Liczba jako indeks dolny.
    private static string Sub(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));

    // Liczba jako wykładnik.
    private static string Sup(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']));

    // Ten sam krok z nowym numerem.
    private static SolutionStep Renumber(SolutionStep step, int number) =>
        new(number, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);

    // Krok rozwiązania.
    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
