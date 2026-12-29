// Biblioteki: kolekcje, algebra, równania, odwrotna transformata, zapis zadań, funkcje czasu i poziomy rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw typowych błędów.
namespace BlokLab.Engine.Laplace.Mistakes;

/// <summary>
/// Recognises the typical mistakes of a student (LRR-021, docs/MATH.md §12.10): the program solves the task again
/// „spoiled” in every known way (a lost or wrongly signed initial condition, s·x(0⁺) swapped with x′(0⁺), a constant
/// without 1/s, a pole with the wrong sign, 1/(n−1)! left out, the constant before ℒ⁻¹ lost, completing the square wrongly)
/// and compares the student's f(t) exactly with each spoiled result.
/// </summary>
// Rozpoznawanie typowych błędów przez porównanie z wynikami „zepsutymi” w znany sposób.
public static class MistakeDiagnosis
{
    // Symbol s jako funkcja wymierna.
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);

    /// <summary>The mistakes behind <paramref name="answer"/> to the differential equation <paramref name="task"/>.</summary>
    // Rozpoznaje błędy w rozwiązaniu równania różniczkowego.
    public static MistakeReport Diagnose(OdeTask task, TimeExpr answer)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Poprawne rozwiązanie…
        if (!OdeExplainer.TryExplain(task, DetailLevel.Brief, out OdeSolution? solution, out _))
        {
            // …brak: nie ma z czym porównać.
            return new MistakeReport(false, []);
        }

        // Wynik poprawny.
        TimeExpr correct = TimeExpr.From(solution.Result);
        // Wyniki zepsute: w transformacie i w wyniku.
        return Report(answer, correct, [.. EquationCandidates(task, solution.Transform), .. ResultCandidates(correct)]);
    }

    /// <summary>The mistakes behind <paramref name="answer"/> to „znajdź oryginał” <paramref name="task"/>.</summary>
    // Rozpoznaje błędy w szukaniu oryginału.
    public static MistakeReport Diagnose(SFunctionTask task, TimeExpr answer)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Odpowiedź nie może być null.
        ArgumentNullException.ThrowIfNull(answer);
        // Poprawny oryginał z residuami (bez opóźnienia)…
        if (!task.Delay.IsZero || !ResidueInverse.TrySolve(task.Function, out PreparedInverse? prepared, out ImmutableArray<ResiduePole> poles, out TimeExpr? correct, out _))
        {
            // …brak: nie ma z czym porównać.
            return new MistakeReport(false, []);
        }

        // Stała sprzed ℒ⁻¹.
        RationalFunction constant = RationalFunction.Constant(prepared.Constant);
        // Suma residuów.
        TimeExpr residues = poles.Aggregate(TimeExpr.Zero, (sum, pole) => sum + pole.Original);
        // Impulsy (część niewłaściwa).
        TimeExpr impulses = prepared.Impulses;
        // Wyniki zepsute.
        var candidates = new List<(MistakeKind Kind, TimeExpr Result)>(ResultCandidates(correct));
        // Zgubiona stała (tylko gdy jest inna niż 1).
        if (!prepared.Constant.Equals(BigRational.One))
        {
            // Same residua.
            candidates.Add((MistakeKind.LostConstant, impulses + residues));
        }

        // Bieguny wielokrotne rzędu ≥ 3 (dla n = 2 czynnik 1/1! = 1)…
        if (poles.Any(pole => pole.Multiplicity >= 3))
        {
            // …każde residuum bez 1/(n−1)!, czyli razy (n−1)!.
            candidates.Add((MistakeKind.MissingFactorial, impulses + poles.Aggregate(TimeExpr.Zero, (sum, pole) => sum + pole.Original.Times(RationalFunction.Constant(Factorial(pole.Multiplicity - 1)))).Times(constant)));
        }

        // Raport.
        return Report(answer, correct, candidates);
    }

    // Porównanie odpowiedzi z poprawnym wynikiem i z zepsutymi.
    private static MistakeReport Report(TimeExpr answer, TimeExpr correct, IEnumerable<(MistakeKind Kind, TimeExpr Result)> candidates)
    {
        // Poprawna…
        if (Same(answer, correct))
        {
            // …bez błędów.
            return new MistakeReport(true, []);
        }

        // Rodzaje błędów, które dają dokładnie tę odpowiedź (każdy raz, w kolejności rodzajów).
        ImmutableArray<Mistake> found = [.. candidates
            .Where(candidate => !Same(candidate.Result, correct) && Same(candidate.Result, answer))
            .Select(candidate => candidate.Kind)
            .Distinct()
            .Order()
            .Select(kind => new Mistake(kind, Describe(kind)))];
        // Raport.
        return new MistakeReport(false, found);
    }

    // Równe funkcje czasu (różnica zero).
    private static bool Same(TimeExpr left, TimeExpr right) => (left - right).IsZero;

    // Błędy w transformacie równania: X(s) z zepsutymi warunkami albo wymuszeniem, potem oryginał.
    private static IEnumerable<(MistakeKind Kind, TimeExpr Result)> EquationCandidates(OdeTask task, RationalFunction transform) =>
        // Każde zepsute X(s), które da się odwrócić.
        TransformCandidates(task, transform).Select(candidate => (candidate.Kind, Result: Original(candidate.Transform))).Where(candidate => candidate.Result is not null).Select(candidate => (candidate.Kind, candidate.Result!));

    /// <summary>
    /// The transforms X(s) that the typical mistakes give for the equation <paramref name="task"/> whose correct transform is
    /// <paramref name="transform"/> (a lost or negated condition, swapped s·x(0⁺) and x′(0⁺), a constant without 1/s); empty
    /// for an equation with an integral, delayed signals or derivatives of the input.
    /// </summary>
    // Zepsute X(s) dla typowych błędów (także do sprawdzania kroku).
    public static IEnumerable<(MistakeKind Kind, RationalFunction Transform)> TransformCandidates(OdeTask task, RationalFunction transform)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Transformata nie może być null.
        ArgumentNullException.ThrowIfNull(transform);
        // Kandydaci.
        return TransformCandidatesOf(task, transform);
    }

    // Zepsute X(s) (iterator po sprawdzeniu argumentów).
    private static IEnumerable<(MistakeKind Kind, RationalFunction Transform)> TransformCandidatesOf(OdeTask task, RationalFunction transform)
    {
        // Równanie.
        LinearOde ode = task.Equation;
        // Tylko zwykłe równanie (bez całki, sygnałów przesuniętych i pochodnych wymuszenia).
        if (!ode.Integral.IsZero || !ode.Shifted.IsEmpty || !ode.Inputs.IsEmpty)
        {
            // Nic.
            yield break;
        }

        // Warunki x⁽ʲ⁾(0⁺).
        ImmutableArray<RationalFunction> conditions = task.ConditionsOrZero();
        // Wymuszenie w s.
        RationalFunction forcing = ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // Poprawne X(s) z tego samego wzoru musi się zgadzać z rozwiązaniem (inaczej nie zgadujemy).
        if (!(TransformOf(ode, forcing, conditions, swap: false) - transform).IsZero)
        {
            // Nic.
            yield break;
        }

        // Zgubiony warunek: każdy niezerowy po kolei.
        for (int j = 0; j < conditions.Length; j++)
        {
            // Niezerowy…
            if (!conditions[j].IsZero)
            {
                // …bez niego.
                yield return (MistakeKind.LostCondition, TransformOf(ode, forcing, conditions.SetItem(j, RationalFunction.Zero), swap: false));
            }
        }

        // Zły znak przy x(0⁺).
        if (conditions.Length > 0 && !conditions[0].IsZero)
        {
            // Z plusem.
            yield return (MistakeKind.ConditionSign, TransformOf(ode, forcing, conditions.SetItem(0, -conditions[0]), swap: false));
        }

        // Zamienione s·x(0⁺) i x′(0⁺) (rząd ≥ 2).
        if (ode.Order >= 2)
        {
            // Zamienione.
            yield return (MistakeKind.SwappedConditions, TransformOf(ode, forcing, conditions, swap: true));
        }

        // Stała z wymuszenia bez 1/s.
        RationalFunction constants = ode.Forcing.Where(term => term.Power == 0 && term.Rate.IsZero && term.Shape == TimeShape.Plain).Aggregate(RationalFunction.Zero, (sum, term) => sum + term.Coefficient);
        // Jest stała…
        if (!constants.IsZero)
        {
            // …zapisana bez 1/s.
            yield return (MistakeKind.ConstantWithoutS, TransformOf(ode, forcing - (constants / S) + constants, conditions, swap: false));
        }
    }

    // X(s) = (F(s) + Σₖ aₖ Σⱼ s^(k−1−j)·x⁽ʲ⁾(0⁺)) / Σₖ aₖ sᵏ; swap: s·x(0⁺) ↔ x′(0⁺) w potęgach s.
    private static RationalFunction TransformOf(LinearOde ode, RationalFunction forcing, ImmutableArray<RationalFunction> conditions, bool swap)
    {
        // Licznik: wymuszenie.
        RationalFunction top = forcing;
        // Mianownik: wielomian charakterystyczny.
        RationalFunction bottom = RationalFunction.Zero;
        // Każda pochodna…
        for (int k = 0; k < ode.Coefficients.Length; k++)
        {
            // …aₖ sᵏ w mianowniku…
            bottom += ode.Coefficients[k] * Power(k);
            // …i warunki z ℒ{x⁽ᵏ⁾}.
            for (int j = 0; j < k && j < conditions.Length; j++)
            {
                // Potęga s przy x⁽ʲ⁾(0⁺): przy zamianie j = 0 i j = 1 mają potęgi na odwrót.
                int power = swap && k >= 2 && j <= 1 ? k - 1 - (1 - j) : k - 1 - j;
                // Składnik.
                top += ode.Coefficients[k] * Power(power) * conditions[j];
            }
        }

        // X(s).
        return top / bottom;
    }

    // sⁿ.
    private static RationalFunction Power(int n) => Enumerable.Repeat(S, n).Aggregate(RationalFunction.One, (product, factor) => product * factor);

    // Oryginał funkcji wymiernej (residua) albo null.
    private static TimeExpr? Original(RationalFunction function) =>
        ResidueInverse.TrySolve(function, out _, out _, out TimeExpr? original, out _) ? original : null;

    // Błędy w wyniku: zły znak bieguna i dopełnienie do kwadratu.
    private static IEnumerable<(MistakeKind Kind, TimeExpr Result)> ResultCandidates(TimeExpr correct)
    {
        // Składniki falowe (bez impulsów).
        List<TimeWave> waves = [.. correct.Terms.OfType<TimeWave>()];
        // Wszystkie składniki to fale…
        if (waves.Count != correct.Terms.Length)
        {
            // …inaczej nic.
            yield break;
        }

        // Zły znak bieguna: e^(at) → e^(−at).
        if (waves.Any(wave => !wave.Rate.IsZero))
        {
            // Wszystkie wykładniki z przeciwnym znakiem.
            yield return (MistakeKind.PoleSign, TimeExpr.Of(waves.Select(wave => (TimeExprTerm)new TimeWave(wave.Coefficient, wave.Power, -wave.Rate, wave.Shape, wave.Shape == WaveShape.Plain ? null : wave.Frequency, wave.Delay))));
        }

        // Sinusy z dopełnienia do kwadratu…
        if (waves.Any(wave => wave.Shape == WaveShape.Sine))
        {
            // …bez dzielenia przez ω (2·ℒ⁻¹[1/((s+2)² + 3²)] = 2 sin 3t)…
            yield return (MistakeKind.CompletingSquare, TimeExpr.Of(waves.Select(wave => wave.Shape == WaveShape.Sine ? wave.WithCoefficient(wave.Coefficient * wave.Frequency) : wave)));
            // …albo z licznikiem bez drugiej części (s + 4 jako samo s + 2).
            yield return (MistakeKind.CompletingSquare, TimeExpr.Of(waves.Where(wave => wave.Shape != WaveShape.Sine)));
        }
    }

    // n!.
    private static BigRational Factorial(int n) => Enumerable.Range(1, Math.Max(0, n)).Aggregate(BigRational.One, (product, k) => product * new BigRational(k));

    /// <summary>The Polish description of the mistake <paramref name="kind"/> (what is wrong and the right rule).</summary>
    // Opis błędu po polsku: co jest nie tak i jak to poprawić.
    public static string Describe(MistakeKind kind) => kind switch
    {
        // Zgubiony warunek.
        MistakeKind.LostCondition => "Zgubiony warunek początkowy: ℒ{x′} = sX(s) − x(0⁺), a przy wyższych pochodnych odejmujemy każdy warunek z kolejną niższą potęgą s (W5).",
        // Zły znak.
        MistakeKind.ConditionSign => "Zły znak przy x(0⁺): ℒ{x′} = sX(s) − x(0⁺), a nie sX(s) + x(0⁺) (W5).",
        // Zamiana.
        MistakeKind.SwappedConditions => "Zamienione wyrazy przy drugiej pochodnej: ℒ{x″} = s²X(s) − s·x(0⁺) − x′(0⁺); s stoi przy x(0⁺), nie przy x′(0⁺).",
        // Stała bez 1/s.
        MistakeKind.ConstantWithoutS => "Transformata stałej bez 1/s: ℒ{4} = 4/s, a nie 4 (T2).",
        // Zły znak bieguna.
        MistakeKind.PoleSign => "Zły znak bieguna: czynnik s + a daje biegun s = −a i oryginał e^(−at), nie e^(at).",
        // Pominięte 1/(n−1)!.
        MistakeKind.MissingFactorial => "Pominięty czynnik 1/(n−1)! we wzorze na residuum w biegunie n-krotnym (dla n = 3 to 1/2).",
        // Zgubiona stała.
        MistakeKind.LostConstant => "Zgubiona stała wyciągnięta przed ℒ⁻¹: sumę residuów trzeba jeszcze przez nią pomnożyć.",
        // Dopełnienie do kwadratu.
        _ => "Błąd w dopełnieniu do kwadratu: licznik rozbij na (s − σ) i stałą, a przy sinusie dopisz ω/ω, np. 2/((s + 2)² + 3²) = (2/3)·3/((s + 2)² + 3²).",
    };
}
