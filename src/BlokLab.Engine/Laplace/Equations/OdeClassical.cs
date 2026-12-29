// Niezmienne tablice.
using System.Collections.Immutable;
// Atrybuty analizy null.
using System.Diagnostics.CodeAnalysis;
// Liczby i funkcje wymierne.
using BlokLab.Algebra;
// Wzory do wyświetlenia.
using BlokLab.Algebra.Display;
// Kroki rozwiązania.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The second method for an equation (LRR-009), the classical one: the characteristic equation and its roots, the general
/// solution of the homogeneous equation, a particular solution by undetermined coefficients (multiplied by tˢ when the
/// forcing is in resonance with a root of multiplicity s), and the constants from the initial conditions.
/// </summary>
// Metoda klasyczna (klasa statyczna).
public static class OdeClassical
{
    // Zmienna równania charakterystycznego.
    private static readonly MathNode Lambda = new MathNode.Symbol("λ");

    // Zmienna czasu.
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>
    /// Solves <paramref name="ode"/> with x(0⁺), x′(0⁺), … in <paramref name="conditions"/>; the step <paramref name="number"/>
    /// shows the work. False (with a Polish reason) for delayed signals or roots that need new symbols.
    /// </summary>
    // Rozwiązanie metodą klasyczną.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, int number, out ImmutableArray<ParamTimeTerm> result, [NotNullWhen(true)] out SolutionStep? step, [NotNullWhen(false)] out string? error)
    {
        // Rachunek…
        if (!TryWork(ode, conditions, out Work? work, out error))
        {
            // …nie wyszedł.
            (result, step) = ([], null);
            // Porażka.
            return false;
        }

        // Wynik.
        result = work.Result;
        // Krok z rachunkiem.
        step = Step(number, ode, work.Characteristic, work.Factors, work.Homogeneous, work.Trial, work.Particular, work.Constants, work.Result);
        // Sukces.
        return true;
    }

    // Rachunek metody klasycznej: wielomian, czynniki, bazy, współczynniki, stałe, wynik.
    private sealed record Work(
        ParamPolynomial Characteristic,
        List<(ParamFactor Factor, int Power)> Factors,
        List<ParamTimeTerm> Homogeneous,
        List<ParamTimeTerm> Trial,
        RationalFunction[] Coefficients,
        ImmutableArray<ParamTimeTerm> Particular,
        RationalFunction[] Constants,
        ImmutableArray<ParamTimeTerm> Result);

    // Liczy wszystko, co potrzebne do kroku i do toku.
    private static bool TryWork(LinearOde ode, IReadOnlyList<RationalFunction> conditions, [NotNullWhen(true)] out Work? work, [NotNullWhen(false)] out string? error)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Warunki nie mogą być null.
        ArgumentNullException.ThrowIfNull(conditions);
        // Na razie nic.
        work = null;
        // Sygnały opóźnione i całka: tylko metoda operatorowa.
        if (!ode.Shifted.IsEmpty || !ode.Integral.IsZero || conditions.Count != ode.Order)
        {
            // Powód.
            error = "Metoda klasyczna nie obejmuje sygnałów opóźnionych.";
            // Porażka.
            return false;
        }

        // Wielomian charakterystyczny.
        ParamPolynomial characteristic = ParamPolynomial.FromAscending(ode.Coefficients);
        // Pierwiastki (czynniki) z podpowiedzią z wymuszenia; bez nowych symboli…
        if (!ParamFactorization.TryFactor(characteristic, ode.Forcing.Select(term => term.Factor()), ode.Parameters, out _, out List<(ParamFactor Factor, int Power)>? factors, out List<(Symbol Root, RationalFunction Square)>? roots, out error) || roots.Count > 0)
        {
            // …powód…
            error ??= "Metoda klasyczna nie obejmuje częstości zapisanej pierwiastkiem z parametrów.";
            // …porażka.
            return false;
        }

        // Baza rozwiązania jednorodnego: tʲe^(λt) albo tʲe^(σt)cos ωt i tʲe^(σt)sin ωt.
        List<ParamTimeTerm> homogeneous = [.. factors.SelectMany(f => Basis(f.Factor, f.Power))];
        // Przewidywana całka szczególna.
        List<ParamTimeTerm> trial = Trial(ode, factors);
        // Współczynniki całki szczególnej z porównania wyrazów…
        if (!TryMatch(ode, trial, out RationalFunction[]? particular))
        {
            // …powód…
            error = "Nie udało się dobrać całki szczególnej.";
            // …porażka.
            return false;
        }

        // Całka szczególna.
        ImmutableArray<ParamTimeTerm> xp = TimeCalculus.Combine(trial.Select((term, i) => term.WithCoefficient(particular[i])));
        // Układ na stałe C₁…Cₙ: x⁽ᵏ⁾(0⁺) = warunek.
        var matrix = new RationalFunction[ode.Order, ode.Order + 1];
        // Pochodne funkcji bazy i całki szczególnej, liczone raz (LRR-022).
        ImmutableArray<ImmutableArray<ParamTimeTerm>>[] basis = [.. homogeneous.Select(term => TimeCalculus.Derivatives([term], ode.Order))];
        // Pochodne całki szczególnej.
        ImmutableArray<ImmutableArray<ParamTimeTerm>> particularDerivatives = TimeCalculus.Derivatives(xp, ode.Order);
        // Dla każdego warunku…
        for (int k = 0; k < ode.Order; k++)
        {
            // …dla każdej funkcji bazy…
            for (int j = 0; j < homogeneous.Count; j++)
            {
                // …wartość pochodnej w zerze…
                matrix[k, j] = TimeCalculus.ValueAtZero(basis[j][k]);
            }

            // …prawa strona: warunek minus to, co daje całka szczególna.
            matrix[k, ode.Order] = conditions[k] - TimeCalculus.ValueAtZero(particularDerivatives[k]);
        }

        // Stałe…
        if (!TrySolveLinear(matrix, ode.Order, ode.Order, out RationalFunction[]? constants))
        {
            // …powód…
            error = "Nie udało się wyznaczyć stałych z warunków początkowych.";
            // …porażka.
            return false;
        }

        // Wynik: x = xₕ + xₚ.
        ImmutableArray<ParamTimeTerm> result = TimeCalculus.Combine(homogeneous.Select((term, j) => term.WithCoefficient(constants[j])).Concat(xp));
        // Rachunek.
        work = new Work(characteristic, factors, homogeneous, trial, particular, xp, constants, result);
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    /// <summary>
    /// The whole solution by the classical method, step by step as in the classes (LRR-011): data, characteristic equation,
    /// homogeneous solution, particular solution, constants from the initial conditions, result. For comparing the methods.
    /// </summary>
    // Tok metody klasycznej.
    public static bool TryExplain(LinearOde ode, IReadOnlyList<RationalFunction> conditions, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? error)
    {
        // Na razie nic.
        solution = null;
        // Rachunek…
        if (!TryWork(ode, conditions, out Work? work, out error))
        {
            // …nie wyszedł.
            return false;
        }

        // x(t).
        MathNode x = new MathNode.Evaluated(ode.UnknownSymbol, Time);
        // Kroki.
        var steps = new List<SolutionStep>
        {
            // Dane: równanie i warunki.
            new(1, "Dane", "klasyczna.dane", Text("Równanie i warunki początkowe przepisane z zadania."), [ode.ToMathNode(), Conditions(ode, conditions)], kind: StepKind.Data),
            // Równanie charakterystyczne.
            new(2, "Równanie charakterystyczne", "klasyczna.charakterystyczne",
                Text("Przewidujemy rozwiązanie e^(λt): każda pochodna daje czynnik λ, więc równanie jednorodne zamienia się w wielomian. Jego pierwiastki z krotnościami:"),
                [new MathNode.Text("aₙλⁿ + … + a₁λ + a₀ = 0"), MathNode.EquationOf(Polynomial(work.Characteristic), new MathNode.Number(BigRational.Zero)), Roots(work.Factors)]),
            // Rozwiązanie jednorodne.
            new(3, "Rozwiązanie ogólne równania jednorodnego", "klasyczna.jednorodne",
                Text("Pierwiastek λ krotności k daje C·e^(λt), C·t·e^(λt), …, C·tᵏ⁻¹·e^(λt); para σ ± jω daje e^(σt)(C·cos ωt + D·sin ωt)."),
                [new MathNode.Text("λ k-krotny: C₁e^(λt) + C₂te^(λt) + … + Cₖtᵏ⁻¹e^(λt)"), MathNode.EquationOf(Subscripted(ode, "h"), Combination(work.Homogeneous))]),
        };
        // Jest wymuszenie…
        if (work.Trial.Count > 0)
        {
            // …współczynniki A…
            MathNode coefficients = MathNode.RowOf([.. work.Coefficients.Select((value, i) => (MathNode)MathNode.RowOf(new MathNode.Text(i > 0 ? ",  " : ""), MathNode.EquationOf(new MathNode.Symbol("A", (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), ParamValue.Signed(value))))]);
            // …krok całki szczególnej.
            steps.Add(new(steps.Count + 1, "Całka szczególna metodą przewidywań", "klasyczna.szczegolna",
                Text("Przewidujemy całkę tej samej postaci co wymuszenie (gdy wymuszenie trafia w pierwiastek krotności s, mnożymy przez tˢ), podstawiamy do równania i porównujemy współczynniki przy tych samych funkcjach."),
                [MathNode.EquationOf(Subscripted(ode, "p"), Combination(work.Trial, "A")), coefficients, MathNode.EquationOf(Subscripted(ode, "p"), TimeDisplay.Sum(work.Particular))]));
        }

        // Rozwiązanie ogólne: xₕ + xₚ.
        MathNode general = work.Particular.IsEmpty
            ? Combination(work.Homogeneous)
            : MathNode.SumOf([.. Terms(Combination(work.Homogeneous)), .. work.Particular.Select(TimeDisplay.Term)]);
        // Równania warunków.
        var equations = new List<MathNode> { MathNode.EquationOf(x, general) };
        // Dla każdego warunku…
        for (int k = 0; k < ode.Order; k++)
        {
            // …składniki z C…
            List<MathNode.SumTerm> sum = [.. work.Homogeneous
                .Select((term, j) => (Value: TimeCalculus.ValueAtZero(TimeCalculus.Derivative([term], k)), Index: j))
                .Where(pair => !pair.Value.IsZero)
                .Select(pair => ParamValue.Term(pair.Value, new MathNode.Symbol("C", (pair.Index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))))];
            // …i z całki szczególnej…
            RationalFunction fromParticular = TimeCalculus.ValueAtZero(TimeCalculus.Derivative(work.Particular, k));
            // …niezerowa…
            if (!fromParticular.IsZero)
            {
                // …dodajemy.
                sum.Add(new MathNode.SumTerm(ParamValue.IsNegative(fromParticular), ParamValue.Factor(ParamValue.Abs(fromParticular))));
            }

            // …równanie warunku.
            equations.Add(MathNode.EquationOf(
                new MathNode.Evaluated(k == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, k), new MathNode.OneSided(new MathNode.Number(BigRational.Zero))),
                sum switch { [] => new MathNode.Number(BigRational.Zero), [{ Negative: false } one] => one.Node, _ => MathNode.SumOf(sum) },
                ParamValue.Signed(conditions[k])));
        }

        // Stałe.
        equations.Add(MathNode.RowOf([.. work.Constants.Select((c, j) => (MathNode)MathNode.RowOf(new MathNode.Text(j > 0 ? ",  " : ""), MathNode.EquationOf(new MathNode.Symbol("C", (j + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), ParamValue.Signed(c))))]));
        // Krok stałych.
        steps.Add(new(steps.Count + 1, "Stałe z warunków początkowych", "klasyczna.stale", Text("Rozwiązanie ogólne to xₕ + xₚ. Podstawiamy t = 0⁺ do niego i do jego pochodnych i rozwiązujemy układ równań na stałe C."), equations));
        // Wynik.
        MathNode final = MathNode.EquationOf(x, new MathNode.Boxed(TimeDisplay.Folded(work.Result) ?? TimeDisplay.Shared(work.Result) ?? TimeDisplay.Sum(work.Result)));
        // Krok wyniku.
        steps.Add(new(steps.Count + 1, "Wynik", "klasyczna.wynik", Text("Stałe wstawione do rozwiązania ogólnego."), [final], kind: StepKind.Result));
        // Co sprawdzono.
        var verified = new List<string>();
        // Podstawienie do równania.
        if (OdeSubstitution.Holds(ode, work.Result))
        {
            // Tożsamość.
            verified.Add("podstawienie do równania");
        }

        // Metoda operatorowa.
        if (OdeSolver.TrySolve(ode, conditions, out OdeSolution? operational, out _) && TimeCalculus.Combine(work.Result.Concat(operational.Result.Select(t => t.WithCoefficient(-t.Coefficient)))).All(t => Surds.Reduce(t.Coefficient).IsZero))
        {
            // Zgodne.
            verified.Add("metoda operatorowa (transformata Laplace’a)");
        }

        // Rozwiązanie.
        solution = new Solution($"Równanie różniczkowe rzędu {ode.Order}: metoda klasyczna", "Metoda klasyczna: równanie charakterystyczne, rozwiązanie jednorodne, całka szczególna, stałe z warunków.", steps, final, verifiedBy: verified);
        // Sukces.
        return true;
    }

    // Opis kroku jako tekst.
    private static RichText Text(string text) => new RichTextBuilder().AddText(text).Build();

    // Warunki początkowe w jednym wierszu.
    private static MathNode Conditions(LinearOde ode, IReadOnlyList<RationalFunction> conditions) => MathNode.RowOf([.. conditions.Select((value, k) => (MathNode)MathNode.RowOf(
        // Przecinek między warunkami.
        new MathNode.Text(k > 0 ? ",  " : ""),
        // x⁽ᵏ⁾(0⁺) = wartość.
        MathNode.EquationOf(new MathNode.Evaluated(k == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, k), new MathNode.OneSided(new MathNode.Number(BigRational.Zero))), ParamValue.Signed(value))))]);

    // Pierwiastki w jednym wierszu.
    private static MathNode Roots(List<(ParamFactor Factor, int Power)> factors) =>
        // Każdy pierwiastek z krotnością.
        MathNode.RowOf([.. factors.Select((f, i) => (MathNode)new MathNode.Text((i > 0 ? ";  " : "") + RootText(f.Factor, f.Power)))]);

    // Składniki sumy (albo jeden).
    private static IEnumerable<MathNode.SumTerm> Terms(MathNode node) =>
        // Suma: jej składniki; inaczej jeden dodatni.
        node is MathNode.Sum sum ? sum.Terms : [new MathNode.SumTerm(false, node)];

    // Funkcje bazy dla czynnika krotności m.
    private static IEnumerable<ParamTimeTerm> Basis(ParamFactor factor, int multiplicity)
    {
        // Dla każdej potęgi t…
        for (int j = 0; j < multiplicity; j++)
        {
            // …pierwiastek rzeczywisty…
            if (!factor.IsQuadratic)
            {
                // …tʲe^(λt).
                yield return new ParamTimeTerm(RationalFunction.One, j, factor.Pole);
            }
            // …para zespolona…
            else
            {
                // …cosinus…
                yield return new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Cosine, factor.Omega);
                // …i sinus.
                yield return new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Sine, factor.Omega);
            }
        }
    }

    // Przewidywanie: dla wyrazu tⁿe^(pt)(cos/sin ωt) wielomian stopnia n razy tˢ (s = krotność pierwiastka p albo p ± jω).
    private static List<ParamTimeTerm> Trial(LinearOde ode, List<(ParamFactor Factor, int Power)> factors)
    {
        // Funkcje próbne bez powtórzeń.
        var trial = new List<ParamTimeTerm>();
        // Dla każdego wyrazu wymuszenia…
        foreach (ParamTimeTerm forcing in ode.Forcing)
        {
            // …krotność rezonansu…
            int s = factors.Where(f => Resonates(f.Factor, forcing)).Sum(f => f.Power);
            // …każda potęga t…
            for (int j = 0; j <= forcing.Power; j++)
            {
                // …kształty: zwykły albo cos i sin…
                TimeShape[] shapes = forcing.Shape == TimeShape.Plain ? [TimeShape.Plain] : [TimeShape.Cosine, TimeShape.Sine];
                // …każdy kształt…
                foreach (TimeShape shape in shapes)
                {
                    // …funkcja próbna…
                    var term = new ParamTimeTerm(RationalFunction.One, s + j, forcing.Rate, shape, forcing.Frequency);
                    // …bez powtórzeń.
                    if (!trial.Any(t => Key(t) == Key(term)))
                    {
                        // Dodajemy.
                        trial.Add(term);
                    }
                }
            }
        }

        // Funkcje próbne.
        return trial;
    }

    // Czy wymuszenie trafia w pierwiastek charakterystyczny (rezonans).
    private static bool Resonates(ParamFactor factor, ParamTimeTerm forcing) => forcing.Shape == TimeShape.Plain
        // Pierwiastek rzeczywisty równy wykładnikowi.
        ? !factor.IsQuadratic && factor.Pole == forcing.Rate
        // Para σ ± jω równa wykładnikowi i częstości.
        : factor.IsQuadratic && factor.Pole == forcing.Rate && Surds.Reduce((factor.Omega * factor.Omega) - (forcing.Frequency * forcing.Frequency)).IsZero;

    // Klucz wyrazu: potęga t, wykładnik, kształt, częstość.
    private static (int Power, RationalFunction Rate, TimeShape Shape, RationalFunction Frequency) Key(ParamTimeTerm term) =>
        // Bez współczynnika.
        (term.Power, term.Rate, term.Shape, term.Shape == TimeShape.Plain ? RationalFunction.Zero : term.Frequency);

    // Lewa strona równania dla funkcji: Σ aₖ φ⁽ᵏ⁾.
    private static ImmutableArray<ParamTimeTerm> Apply(LinearOde ode, ParamTimeTerm function)
    {
        // Pochodne liczone raz.
        ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives([function], ode.Order);
        // Każda pochodna razy współczynnik, zebrane.
        return TimeCalculus.Combine(Enumerable.Range(0, ode.Order + 1).SelectMany(k => derivatives[k].Select(t => t.WithCoefficient(t.Coefficient * ode.Coefficients[k]))));
    }

    // Współczynniki całki szczególnej: porównanie wyrazów po obu stronach.
    private static bool TryMatch(LinearOde ode, List<ParamTimeTerm> trial, [NotNullWhen(true)] out RationalFunction[]? coefficients)
    {
        // Lewa strona dla każdej funkcji próbnej.
        ImmutableArray<ParamTimeTerm>[] images = [.. trial.Select(term => Apply(ode, term))];
        // Wszystkie rodzaje wyrazów (po kolei, bez powtórzeń).
        var keys = new List<(int, RationalFunction, TimeShape, RationalFunction)>();
        // Z obu stron…
        foreach (ParamTimeTerm term in images.SelectMany(image => image).Concat(ode.Forcing))
        {
            // …nowy rodzaj…
            if (!keys.Contains(Key(term)))
            {
                // …dodajemy.
                keys.Add(Key(term));
            }
        }

        // Macierz: wiersz na rodzaj wyrazu, kolumna na funkcję próbną, ostatnia to wymuszenie.
        var matrix = new RationalFunction[keys.Count, trial.Count + 1];
        // Dla każdego rodzaju…
        for (int row = 0; row < keys.Count; row++)
        {
            // …współczynniki funkcji próbnych…
            for (int column = 0; column < trial.Count; column++)
            {
                // …przy tym rodzaju (albo 0).
                matrix[row, column] = CoefficientAt(images[column], keys[row]);
            }

            // …i wymuszenia.
            matrix[row, trial.Count] = CoefficientAt(ode.Forcing, keys[row]);
        }

        // Rozwiązanie układu.
        return TrySolveLinear(matrix, keys.Count, trial.Count, out coefficients);
    }

    // Współczynnik przy danym rodzaju wyrazu.
    private static RationalFunction CoefficientAt(IEnumerable<ParamTimeTerm> terms, (int, RationalFunction, TimeShape, RationalFunction) key) =>
        // Suma pasujących (po zebraniu jest najwyżej jeden).
        terms.Where(term => Key(term) == key).Aggregate(RationalFunction.Zero, (sum, term) => sum + term.Coefficient);

    // Eliminacja Gaussa–Jordana dla układu rows × columns (ostatnia kolumna to prawa strona); false, gdy sprzeczny albo nieoznaczony.
    private static bool TrySolveLinear(RationalFunction[,] matrix, int rows, int columns, [NotNullWhen(true)] out RationalFunction[]? solution)
    {
        // Na razie nic.
        solution = null;
        // Bieżący wiersz.
        int row = 0;
        // Dla każdej kolumny…
        for (int column = 0; column < columns; column++)
        {
            // …wiersz z niezerem…
            int pivot = Enumerable.Range(row, Math.Max(0, rows - row)).FirstOrDefault(r => !matrix[r, column].IsZero, -1);
            // …brak: układ nieoznaczony…
            if (pivot < 0)
            {
                // …porażka.
                return false;
            }

            // Zamiana wierszy.
            for (int k = 0; k <= columns; k++)
            {
                // Element po elemencie.
                (matrix[row, k], matrix[pivot, k]) = (matrix[pivot, k], matrix[row, k]);
            }

            // Element główny.
            RationalFunction lead = matrix[row, column];
            // Dzielimy wiersz.
            for (int k = column; k <= columns; k++)
            {
                // Z uproszczeniem pierwiastków.
                matrix[row, k] = Surds.Reduce(matrix[row, k] / lead);
            }

            // Zerujemy kolumnę w innych wierszach.
            for (int other = 0; other < rows; other++)
            {
                // Inny wiersz z niezerem…
                if (other != row && !matrix[other, column].IsZero)
                {
                    // …mnożnik…
                    RationalFunction times = matrix[other, column];
                    // …odejmujemy.
                    for (int k = column; k <= columns; k++)
                    {
                        // Wiersz główny razy mnożnik.
                        matrix[other, k] = Surds.Reduce(matrix[other, k] - (times * matrix[row, k]));
                    }
                }
            }

            // Następny wiersz.
            row++;
        }

        // Nadmiarowe wiersze muszą dać 0 = 0, inaczej układ sprzeczny.
        if (Enumerable.Range(row, rows - row).Any(r => !matrix[r, columns].IsZero))
        {
            // Sprzeczny.
            return false;
        }

        // Ostatnia kolumna to wynik.
        solution = [.. Enumerable.Range(0, columns).Select(r => matrix[r, columns])];
        // Sukces.
        return true;
    }

    // Krok „druga metoda: metoda klasyczna”.
    private static SolutionStep Step(
        int number,
        LinearOde ode,
        ParamPolynomial characteristic,
        List<(ParamFactor Factor, int Power)> factors,
        List<ParamTimeTerm> homogeneous,
        List<ParamTimeTerm> trial,
        ImmutableArray<ParamTimeTerm> xp,
        RationalFunction[] constants,
        ImmutableArray<ParamTimeTerm> result)
    {
        // Wzory.
        var formulas = new List<MathNode>
        {
            // Równanie charakterystyczne.
            MathNode.EquationOf(Polynomial(characteristic), new MathNode.Number(BigRational.Zero)),
            // Pierwiastki.
            Roots(factors),
            // Rozwiązanie ogólne jednorodnego.
            MathNode.EquationOf(Subscripted(ode, "h"), Combination(homogeneous)),
        };
        // Jest wymuszenie…
        if (trial.Count > 0)
        {
            // …przewidywanie z literami…
            formulas.Add(MathNode.EquationOf(Subscripted(ode, "p"), Combination(trial, "A")));
            // …i znalezione współczynniki.
            formulas.Add(MathNode.EquationOf(Subscripted(ode, "p"), TimeDisplay.Sum(xp)));
        }

        // Stałe z warunków.
        formulas.Add(MathNode.RowOf([.. constants.Select((c, j) => (MathNode)MathNode.RowOf(new MathNode.Text(j > 0 ? ",  " : ""), MathNode.EquationOf(new MathNode.Symbol("C", (j + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)), ParamValue.Signed(c))))]));
        // Wynik.
        formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(ode.UnknownSymbol, Time), TimeDisplay.Sum(result)));
        // Rezonans?
        bool resonance = trial.Any(term => term.Power > ode.Forcing.Where(f => f.Rate == term.Rate).Select(f => f.Power).DefaultIfEmpty(0).Max());
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Druga metoda, bez transformaty: równanie charakterystyczne, rozwiązanie ogólne równania jednorodnego, ")
            .AddText(trial.Count > 0 ? "całka szczególna metodą przewidywań" : "bez całki szczególnej (brak wymuszenia)")
            .AddText(resonance ? " (wymuszenie w rezonansie z pierwiastkiem, więc przewidywanie mnożymy przez t)" : "")
            .AddText(", a stałe C z warunków początkowych.")
            .Build();
        // Krok sprawdzenia (werdykt ustawia wołający po porównaniu).
        return new SolutionStep(number, "druga metoda: metoda klasyczna", "sprawdzenie.klasyczna", body, formulas, kind: StepKind.Check);
    }

    // Wielomian charakterystyczny w λ od najwyższej potęgi.
    private static MathNode Polynomial(ParamPolynomial polynomial)
    {
        // Składniki.
        List<MathNode.SumTerm> terms = [.. Enumerable.Range(0, polynomial.Degree + 1).Reverse()
            .Where(k => !polynomial[k].IsZero)
            .Select(k => k == 0
                ? new MathNode.SumTerm(ParamValue.IsNegative(polynomial[k]), ParamValue.Factor(ParamValue.Abs(polynomial[k])))
                : ParamValue.Term(polynomial[k], k == 1 ? Lambda : new MathNode.Power(Lambda, new MathNode.Number(new BigRational(k)))))];
        // Jeden dodatni sam, inaczej suma.
        return terms is [{ Negative: false } one] ? one.Node : MathNode.SumOf(terms);
    }

    // „λ₁ = −2 (dwukrotny)” albo „λ = σ ± jω”.
    private static string RootText(ParamFactor factor, int power)
    {
        // Krotność słownie.
        string multiplicity = power switch { 1 => "", 2 => " (dwukrotny)", 3 => " (trzykrotny)", _ => $" ({power}-krotny)" };
        // Rzeczywisty albo para.
        return factor.IsQuadratic
            ? $"λ = {TextFormatter.Format(ParamValue.Signed(factor.Pole))} ± j·{TextFormatter.Format(ParamValue.Signed(factor.Omega))}{multiplicity}"
            : $"λ = {TextFormatter.Format(ParamValue.Signed(factor.Pole))}{multiplicity}";
    }

    // xₕ(t), xₚ(t).
    private static MathNode Subscripted(LinearOde ode, string index) =>
        // Litera z indeksem, od t.
        new MathNode.Evaluated(new MathNode.Symbol(ode.Unknown, index), Time);

    // C₁φ₁ + C₂φ₂ + … (albo A₁φ₁ + …).
    private static MathNode Combination(List<ParamTimeTerm> basis, string letter = "C")
    {
        // Składniki.
        List<MathNode.SumTerm> terms = [.. basis.Select((term, i) =>
        {
            // Stała z indeksem.
            var constant = new MathNode.Symbol(letter, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            // Funkcja równa 1: sama stała, inaczej iloczyn.
            bool one = term.Power == 0 && term.Rate.IsZero && term.Shape == TimeShape.Plain;
            // Składnik.
            return new MathNode.SumTerm(false, one ? constant : MathNode.ProductOf([constant, .. TimeDisplay.Magnitude(term) is MathNode.Product product ? (IEnumerable<MathNode>)product.Factors : [TimeDisplay.Magnitude(term)]]));
        })];
        // Jeden sam, inaczej suma.
        return terms switch { [] => new MathNode.Number(BigRational.Zero), [var single] => single.Node, _ => MathNode.SumOf(terms) };
    }
}
