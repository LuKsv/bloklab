// Kolekcje niezmienne, atrybuty null, kultura, BigInteger; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Solves a linear differential equation with constant coefficients by the Laplace transform, step by step as in the
/// solutions of the classes (docs/STYL.md §2): the transform of every element written out, the equation in s, X(s) taken
/// out before the bracket, partial fractions, the table, the result in a frame and the check of the initial conditions
/// and of the equation itself (exact substitution). Coefficients, rates and initial values may hold parameters.
/// </summary>
// Rozwiązanie równania różniczkowego transformatą Laplace’a krok po kroku; klasa statyczna.
public static class OdeSolver
{
    // Znak ℒ.
    private const string LaplaceSign = "ℒ";
    // Znak ℒ⁻¹.
    private const string InverseLaplaceSign = "ℒ⁻¹";

    // Symbol t.
    private static readonly MathNode Time = new MathNode.Symbol("t");

    /// <summary>Solves <paramref name="ode"/> with the values <c>x(0⁺), x′(0⁺), …</c>, all given; on failure a Polish message says why.</summary>
    /// <exception cref="ArgumentException">The number of values is not the order of the equation.</exception>
    // Rozwiązanie bez informacji o niepodanych warunkach.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error) =>
        TrySolve(ode, conditions, [], out solution, out error);

    /// <summary>
    /// Solves <paramref name="ode"/> with the values <c>x(0⁺), x′(0⁺), …</c>; the orders in <paramref name="notGiven"/> were not typed
    /// (their value is 0) and the step „Dane” says that they are assumed. On failure a Polish message says why.
    /// </summary>
    /// <exception cref="ArgumentException">The number of values is not the order of the equation.</exception>
    // Rozwiązanie; notGiven to warunki przyjęte jako 0.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyCollection<int> notGiven, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error) =>
        // Poziom „Jak na zajęciach”.
        TrySolve(ode, conditions, notGiven, DetailLevel.Normal, out solution, out error);

    /// <summary>
    /// Like the other overloads with the level of detail (LRR-008): „Bardzo szczegółowo” adds the step „Podstawienie wyniku do
    /// równania” with every derivative put in; the other levels keep only the short substitution and the method on the badge.
    /// </summary>
    // Rozwiązanie z poziomem szczegółowości.
    public static bool TrySolve(LinearOde ode, IReadOnlyList<RationalFunction> conditions, IReadOnlyCollection<int> notGiven, DetailLevel level, [NotNullWhen(true)] out OdeSolution? solution, [NotNullWhen(false)] out string? error)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Warunki nie mogą być null.
        ArgumentNullException.ThrowIfNull(conditions);
        // Lista niepodanych nie może być null.
        ArgumentNullException.ThrowIfNull(notGiven);
        // Zła liczba warunków…
        if (conditions.Count != ode.Order)
        {
            // …błąd programu.
            throw new ArgumentException($"An equation of order {ode.Order} needs {ode.Order} initial values.", nameof(conditions));
        }

        // Na razie brak rozwiązania.
        solution = null;
        // Całka niewiadomej (LRR-016)…
        if (!ode.Integral.IsZero)
        {
            // …W6 i sprawdzenie pochodną równania.
            return IntegralOdeSolver.TrySolve(ode, conditions, out solution, out error);
        }

        // Są sygnały przesunięte…
        if (!ode.Shifted.IsEmpty)
        {
            // Delayed steps and impulses: linearity and the shift theorem (ShiftedOdeSolver).
            return ShiftedOdeSolver.TrySolve(ode, conditions, notGiven, out solution, out error);
        }

        // Równanie wpisane (do „Dane” i do sprawdzenia).
        LinearOde typed = ode;
        // Porządkowanie przed transformatą, gdy potrzebne (LRR-024); dalej liczymy na równaniu uporządkowanym.
        OdeNormalization.TryExplain(typed, 2, out ode, out SolutionStep? orderStep);
        // Przesunięcie numerów kroków, gdy jest porządkowanie.
        int shift = orderStep is null ? 0 : 1;
        // Kontekst kroków.
        var context = new Context(ode, typed, conditions, [.. notGiven.Where(k => k >= 0 && k < ode.Order).Distinct().Order()]);
        // Transformata X(s).
        RationalFunction transform = context.Transform();
        // Ponad limity (LRR-020)…
        if (OdeLimits.Check(transform) is { } tooLarge)
        {
            // …bez rozwiązania…
            solution = null;
            // …z powodem.
            error = tooLarge;
            // Porażka.
            return false;
        }

        // Licznik.
        ParamPolynomial numerator = ParamPolynomial.FromPolynomial(transform.Numerator);
        // Mianownik.
        ParamPolynomial denominator = ParamPolynomial.FromPolynomial(transform.Denominator);
        // Współczynnik wiodący.
        RationalFunction constant = denominator.Leading;
        // Czynniki.
        List<(ParamFactor Factor, int Power)> factors = [];
        // Nowe symbole pierwiastków.
        List<(Symbol Root, RationalFunction Square)> roots = [];
        // Licznik niezerowy…
        if (!numerator.IsZero)
        {
            // …zajęte nazwy…
            string[] taken = [.. ode.Parameters, .. conditions.SelectMany(ParamValue.Names)];
            // …rozkład mianownika; nie wyszło…
            if (!ParamFactorization.TryFactor(denominator, ode.Forcing.Select(t => t.Factor()), taken, out RationalFunction? found, out List<(ParamFactor Factor, int Power)>? split, out List<(Symbol Root, RationalFunction Square)>? named, out error))
            {
                // …porażka.
                return false;
            }

            // As with numbers: real poles first, then the pairs (the decaying parts before the oscillations).
            (constant, factors, roots) = (found, [.. split.OrderBy(f => f.Factor.IsQuadratic)], named);
        }

        // A frequency written by a new symbol (ω = √(k/m)) is reduced by its square in everything below.
        using IDisposable scope = Surds.Define(roots);

        // The terms that came from the transformations, each with fewer poles than X(s) (task 4), or none.
        List<Piece>? pieces = roots.Count == 0 ? context.Pieces(factors) : null;
        // Ułamki proste: z części osobno albo z całego X(s).
        List<ParamFraction> fractions = pieces is null ? ParamPartialFractions.Of(numerator, constant, factors) : [.. pieces.SelectMany(p => p.Fractions)];
        // Ułamki z oryginałami.
        var parts = new List<(ParamFraction Fraction, IReadOnlyList<ParamTimeTerm> Original)>();
        // Dla każdego ułamka…
        foreach (ParamFraction fraction in fractions)
        {
            // …oryginał.
            parts.Add((fraction, Invert(fraction)));
        }

        // Wynik w czasie.
        ImmutableArray<ParamTimeTerm> result = TimeCalculus.Combine(parts.SelectMany(p => p.Original));
        // Założenia o parametrach.
        IReadOnlyList<MathNode> assumptions = ParamAssumptions.Of(
            [ode.Coefficients[^1], constant, .. factors.Where(f => f.Factor.IsQuadratic).Select(f => f.Factor.Omega), .. Separations(factors)],
            [
                .. ode.Coefficients, .. conditions,
                .. factors.SelectMany(f => new[] { f.Factor.Pole, f.Factor.Omega }),
                .. fractions.SelectMany(f => f.Numerator.Ascending),
                .. parts.SelectMany(p => p.Original).SelectMany(t => new[] { t.Coefficient, t.Rate, t.Frequency }),
                .. result.SelectMany(t => new[] { t.Coefficient, t.Rate, t.Frequency }),
            ],
            [.. roots.Select(r => Context.RootParts(r.Square).Inside)]);
        // Kroki:
        var steps = new List<SolutionStep>
        {
            // …dane…
            context.GivenStep(1, assumptions, roots),
            // …transformaty elementów…
            context.ElementsStep(2 + shift),
            // …równanie w s…
            context.EquationInSStep(3 + shift),
            // …X(s).
            context.TransformStep(4 + shift, transform, numerator, constant, factors),
        };
        // Jest porządkowanie…
        if (orderStep is not null)
        {
            // …zaraz po „Dane”.
            steps.Insert(1, orderStep);
        }

        // Są ułamki…
        if (fractions.Count > 0)
        {
            // …rozkład (części osobno albo całość)…
            steps.Add(pieces is null
                ? context.FractionsStep(steps.Count + 1, numerator, constant, factors, fractions)
                : context.PiecesStep(steps.Count + 1, pieces));
            // …transformata odwrotna.
            steps.Add(context.InverseStep(steps.Count + 1, parts));
        }

        // Wynik.
        steps.Add(context.ResultStep(steps.Count + 1, result));
        // Pochodna sygnału wejściowego (LRR-014)…
        if (OdeInputNote.Step(steps.Count + 1, typed) is { } inputNote)
        {
            // …uwagi przed sprawdzeniem.
            steps.Add(inputNote);
        }

        // Sprawdzenie.
        (SolutionStep check, List<string> verified, List<string> warnings) = context.CheckStep(steps.Count + 1, result, transform);
        // Dodajemy.
        steps.Add(check);
        // Bardzo szczegółowo…
        if (level == DetailLevel.Detailed)
        {
            // …pełne podstawienie wyniku do równania…
            steps.Add(OdeSubstitution.Step(steps.Count + 1, typed, result));
            // …i charakter rozwiązania (LRR-017), gdy współczynniki są liczbami.
            if (OdeCharacter.Step(steps.Count + 1, ode, transform, result) is { } character)
            {
                // …uwagi.
                steps.Add(character);
            }
        }

        // Druga metoda: klasyczna (LRR-009), gdy się da…
        if (OdeClassical.TrySolve(ode, conditions, steps.Count + 1, out ImmutableArray<ParamTimeTerm> classical, out SolutionStep? classicalStep, out _))
        {
            // …dokładne porównanie z metodą operatorową…
            bool same = TimeCalculus.Combine(classical.Concat(result.Select(t => t.WithCoefficient(-t.Coefficient)))).All(t => Surds.Reduce(t.Coefficient).IsZero);
            // …krok z werdyktem…
            SolutionStep judged = new(classicalStep.Number, classicalStep.Title, classicalStep.RuleId, classicalStep.Body, classicalStep.Formulas, kind: StepKind.Check,
                verdict: same ? "zgodne z metodą operatorową" : "niezgodne z metodą operatorową: to błąd programu");
            // …pokazany przy „Bardzo szczegółowo”, a zawsze przy niezgodności (wtedy wynik jest ukryty)…
            if (level == DetailLevel.Detailed || !same)
            {
                // …dodajemy.
                steps.Add(judged);
            }

            // …zgodne przy „Bardzo szczegółowo”: pozycja odznaki.
            if (same && level == DetailLevel.Detailed)
            {
                // Metoda.
                verified.Add("metoda klasyczna");
            }
        }

        // Trzecia metoda: symulacja RK45 (LRR-010), przy „Bardzo szczegółowo” i bez parametrów.
        if (level == DetailLevel.Detailed && Numeric.OdeRk45.Agrees(typed, conditions, result) == true)
        {
            // Pozycja odznaki.
            verified.Add("symulacja numeryczna, różnica < 10⁻⁸");
        }
        // Wynik końcowy.
        MathNode final = Surds.Rewrite(MathNode.EquationOf(context.UnknownOfTime(), TimeDisplay.Folded(result) ?? TimeDisplay.Shared(result) ?? TimeDisplay.Sum(result)));
        // Rozwiązanie.
        solution = new OdeSolution(
            new Solution($"Równanie różniczkowe rzędu {ode.Order}", "Metoda transformaty Laplace’a: rozpisanie każdego elementu, ułamki proste, tablica.", [.. steps.Select(WithRoots)], final, warnings, verified),
            transform,
            result);
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Root symbols (D26) shown as √d in the formulas and in the text of a step.
    private static SolutionStep WithRoots(SolutionStep step)
    {
        // Opis z pierwiastkami.
        RichText body = new([.. step.Body.Segments.Select(segment => segment is RichText.MathSegment math ? math with { Node = Surds.Rewrite(math.Node) } : segment)]);
        // Krok z pierwiastkami.
        return new SolutionStep(step.Number, step.Title, step.RuleId, body, [.. step.Formulas.Select(Surds.Rewrite)], step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);
    }

    // Different factors must stay different: two real poles must not meet (a ≠ b), two pairs with one σ must not have one ω.
    private static IEnumerable<RationalFunction> Separations(List<(ParamFactor Factor, int Power)> factors)
    {
        // Dla każdej pary czynników…
        for (int i = 0; i < factors.Count; i++)
        {
            // …z każdym dalszym…
            for (int j = i + 1; j < factors.Count; j++)
            {
                // …para…
                (ParamFactor a, ParamFactor b) = (factors[i].Factor, factors[j].Factor);
                // …dwa liniowe…
                if (!a.IsQuadratic && !b.IsQuadratic)
                {
                    // …różnica biegunów…
                    yield return a.Pole - b.Pole;
                }
                // …dwa kwadratowe z tym samym σ…
                else if (a.IsQuadratic && b.IsQuadratic && a.Pole == b.Pole)
                {
                    // …różnica ω.
                    yield return a.Omega - b.Omega;
                }
            }
        }
    }

    // A/(s − p)ᵏ → A/(k − 1)! · tᵏ⁻¹e^(pt); (Bs + C)/((s − σ)² + ω²) → B e^(σt) cos ωt + (C + Bσ)/ω · e^(σt) sin ωt.
    private static List<ParamTimeTerm> Invert(ParamFraction fraction)
    {
        // Czynnik.
        ParamFactor factor = fraction.Factor;
        // Liniowy…
        if (!factor.IsQuadratic)
        {
            // …silnia…
            RationalFunction factorial = Enumerable.Range(2, Math.Max(0, fraction.Power - 2)).Aggregate(RationalFunction.One, (acc, i) => acc * i);
            // …t^(k−1)·e^(pt).
            return [new ParamTimeTerm(fraction.Numerator[0] / factorial, fraction.Power - 1, factor.Pole)];
        }

        // Potęga kwadratowego…
        if (fraction.Power > 1)
        {
            // …rezonans.
            return InvertRepeatedPair(fraction);
        }

        // Części cos i sin.
        (RationalFunction cosine, RationalFunction sine) = SquareParts(fraction);
        // Wyrazy.
        var terms = new List<ParamTimeTerm>();
        // Jest cos…
        if (!cosine.IsZero)
        {
            // …dodajemy.
            terms.Add(new ParamTimeTerm(cosine, 0, factor.Pole, TimeShape.Cosine, factor.Omega));
        }

        // Jest sin…
        if (!sine.IsZero)
        {
            // …dodajemy.
            terms.Add(new ParamTimeTerm(sine, 0, factor.Pole, TimeShape.Sine, factor.Omega));
        }

        // Wynik.
        return terms;
    }

    // (Bs + C)/((s − σ)² + ω²)ᵏ, k ≥ 2 (resonance): the original is a sum of tʲe^(σt) cos ωt and tʲe^(σt) sin ωt, j < k
    // (T13, T14, T17 shifted by W2). Their transforms over the common denominator must give the numerator: 2k linear
    // equations for 2k coefficients, solved exactly (the coefficients may hold parameters).
    private static List<ParamTimeTerm> InvertRepeatedPair(ParamFraction fraction)
    {
        // Czynnik.
        ParamFactor factor = fraction.Factor;
        // Liczba niewiadomych.
        int size = 2 * fraction.Power;
        // Cały mianownik.
        ParamPolynomial whole = factor.Base.Pow(fraction.Power);
        // Baza funkcji.
        var basis = new List<ParamTimeTerm>();
        // Dla każdej potęgi t…
        for (int j = 0; j < fraction.Power; j++)
        {
            // …cos…
            basis.Add(new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Cosine, factor.Omega));
            // …sin.
            basis.Add(new ParamTimeTerm(RationalFunction.One, j, factor.Pole, TimeShape.Sine, factor.Omega));
        }

        // Macierz rozszerzona.
        var matrix = new RationalFunction[size, size + 1];
        // Dla każdej funkcji bazy…
        for (int column = 0; column < size; column++)
        {
            // …dopełnienie mianownika…
            ParamPolynomial cofactor = whole.DivideWithRemainder(basis[column].TransformDenominator(), out _);
            // …licznik po sprowadzeniu…
            ParamPolynomial top = basis[column].TransformNumerator() * cofactor;
            // …współczynniki…
            for (int row = 0; row < size; row++)
            {
                // …do kolumny.
                matrix[row, column] = top[row];
            }
        }

        // Prawa strona…
        for (int row = 0; row < size; row++)
        {
            // …licznik ułamka.
            matrix[row, size] = fraction.Numerator[row];
        }

        // Rozwiązanie.
        RationalFunction[] solution = SolveExactly(matrix, size);
        // Niezerowe wyrazy.
        return [.. basis.Select((term, i) => term.WithCoefficient(solution[i])).Where(term => !term.Coefficient.IsZero)];
    }

    // Gaussian elimination over rational functions of the parameters; the system has exactly one solution.
    private static RationalFunction[] SolveExactly(RationalFunction[,] matrix, int size)
    {
        // Dla każdej kolumny…
        for (int column = 0; column < size; column++)
        {
            // …element główny…
            int pivot = Enumerable.Range(column, size - column).First(row => !matrix[row, column].IsZero);
            // …zamiana wierszy…
            for (int k = 0; k <= size; k++)
            {
                // …element po elemencie.
                (matrix[column, k], matrix[pivot, k]) = (matrix[pivot, k], matrix[column, k]);
            }

            // Element główny…
            RationalFunction lead = matrix[column, column];
            // …dzielimy wiersz…
            for (int k = column; k <= size; k++)
            {
                // …z uproszczeniem pierwiastków.
                matrix[column, k] = Surds.Reduce(matrix[column, k] / lead);
            }

            // Dla każdego wiersza…
            for (int row = 0; row < size; row++)
            {
                // …innego, z niezerem…
                if (row != column && !matrix[row, column].IsZero)
                {
                    // …mnożnik…
                    RationalFunction times = matrix[row, column];
                    // …odejmujemy…
                    for (int k = column; k <= size; k++)
                    {
                        // …wiersz główny.
                        matrix[row, k] = Surds.Reduce(matrix[row, k] - (times * matrix[column, k]));
                    }
                }
            }
        }

        // Ostatnia kolumna to wynik.
        return [.. Enumerable.Range(0, size).Select(row => matrix[row, size])];
    }

    // The coefficients of the cosine and sine parts of (Bs + C)/((s − σ)² + ω²).
    private static (RationalFunction Cosine, RationalFunction Sine) SquareParts(ParamFraction fraction)
    {
        // B.
        RationalFunction b = fraction.Numerator[1];
        // C.
        RationalFunction c = fraction.Numerator[0];
        // B i (C + Bσ)/ω.
        return (b, Surds.Reduce((c + (b * fraction.Factor.Pole)) / fraction.Factor.Omega));
    }

    // Jedna część X(s) z przekształceń: licznik, stała, czynniki i jej ułamki proste.
    private sealed record Piece(ParamPolynomial Numerator, RationalFunction Constant, List<(ParamFactor Factor, int Power)> Factors, List<ParamFraction> Fractions);

    // Kontekst budowy kroków.
    private sealed class Context(LinearOde ode, LinearOde typed, IReadOnlyList<RationalFunction> conditions, IReadOnlyList<int> notGiven)
    {

        // Część X(s) opisywana w tej chwili (X₁(s), X₂(s), …), albo null dla całego X(s).
        private MathNode? _subject;

        // X(s), albo opisywana część.
        private MathNode X => _subject ?? new MathNode.Evaluated(ode.TransformSymbol, SDisplay.S);

        // Część numer n: X₁(s).
        private MathNode PieceSymbol(int n) =>
            new MathNode.Evaluated(new MathNode.Symbol(ode.TransformName, n.ToString(CultureInfo.InvariantCulture)), SDisplay.S);

        // The right side split as typed (4/s, −1/(s + 1), the initial values), each over the bracket; null when that does not help.
        public List<Piece>? Pieces(IReadOnlyList<(ParamFactor Factor, int Power)> factors)
        {
            // Only numbers, a plain symbol, and X(s) with three or more poles: then each piece has fewer.
            if (!ode.Parameters.IsEmpty || conditions.SelectMany(ParamValue.Names).Any() || ode.TransformSymbol is not MathNode.Symbol { Subscript: null } || factors.Count < 3)
            {
                // …nie dzielimy.
                return null;
            }

            // Prawa strona po kawałku: wymuszenia…
            List<RationalFunction> right = [.. ode.Forcing.Select(t => t.ToLaplace())];
            // …i warunki początkowe.
            ParamPolynomial initial = ParamPolynomial.Zero;
            // Dla każdego rzędu…
            for (int k = 1; k <= ode.Order; k++)
            {
                // …dodajemy.
                initial += InitialPart(k) * ode.Coefficients[k];
            }

            // Niezerowe warunki…
            if (!initial.IsZero)
            {
                // …osobny kawałek.
                right.Add(initial.ToRational());
            }

            // Jeden kawałek…
            if (right.Count < 2)
            {
                // …nic do dzielenia.
                return null;
            }

            // Części.
            var pieces = new List<Piece>();
            // Dla każdego kawałka…
            foreach (RationalFunction piece in right.Select(r => r / Characteristic().ToRational()))
            {
                // …mianownik na czynniki, najwyżej dwa…
                if (!ParamFactorization.TryFactor(ParamPolynomial.FromPolynomial(piece.Denominator), [], out RationalFunction? c, out List<(ParamFactor Factor, int Power)>? split, out _) || split.Count >= factors.Count)
                {
                    // …inaczej nie warto.
                    return null;
                }

                // …ułamki proste części.
                ParamPolynomial top = ParamPolynomial.FromPolynomial(piece.Numerator);
                // Rzeczywiste bieguny przed parami.
                List<(ParamFactor Factor, int Power)> ordered = [.. split.OrderBy(f => f.Factor.IsQuadratic)];
                // Część.
                pieces.Add(new Piece(top, c, ordered, ParamPartialFractions.Of(top, c, ordered)));
            }

            // Wynik.
            return pieces;
        }

        // Krok rozkładu po częściach: X(s) = X₁(s) + X₂(s) + …, każda rozłożona osobno.
        public SolutionStep PiecesStep(int number, IReadOnlyList<Piece> pieces)
        {
            // Wzory: suma części…
            var formulas = new List<MathNode> { MathNode.EquationOf(X, MathNode.SumOf(pieces.Select((_, i) => MathNode.Plus(PieceSymbol(i + 1))))) };
            // …każda część…
            for (int i = 0; i < pieces.Count; i++)
            {
                // …jej postać.
                formulas.Add(MathNode.EquationOf(PieceSymbol(i + 1), SDisplay.Factored(pieces[i].Numerator, pieces[i].Constant, pieces[i].Factors)));
            }

            // Każda część osobno…
            for (int i = 0; i < pieces.Count; i++)
            {
                // …pod swoją nazwą…
                _subject = PieceSymbol(i + 1);
                // …jej rozkład.
                formulas.AddRange(FractionsStep(number, pieces[i].Numerator, pieces[i].Constant, pieces[i].Factors, pieces[i].Fractions).Formulas);
            }

            // Z powrotem całe X(s).
            _subject = null;
            // Opis.
            RichText body = new RichTextBuilder()
                .AddText("Składniki, które wynikły z przekształceń, zostają osobno: każda część ma mniej biegunów niż całe ")
                .AddMath(X)
                .AddText(", więc rozkładamy je niezależnie (metodą residuów: mnożymy przez czynnik bieguna i podstawiamy biegun), a potem każdą odwracamy z tablicy.")
                .Build();
            // Krok.
            return new SolutionStep(number, $"{ode.TransformName}(s) jako suma prostych części", "ulamki", body, formulas);
        }

        // x(t).
        public MathNode UnknownOfTime() => new MathNode.Evaluated(ode.UnknownSymbol, Time);

        // Warunek x⁽ᵏ⁾(0⁺).
        private MathNode Condition(int order) =>
            new MathNode.Evaluated(order == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, order), new MathNode.OneSided(new MathNode.Number(BigRational.Zero)));

        // Pochodna x(t) danego rzędu.
        private MathNode OfTime(int order) =>
            order == 0 || ode.Notation == DerivativeNotation.Prime
                ? new MathNode.Evaluated(ode.DerivativeNode(order), Time)
                : ode.DerivativeNode(order);

        // ℒ[…].
        private static MathNode L(MathNode argument) => new MathNode.Function(LaplaceSign, argument, FunctionBrackets.Curly);

        // ℒ⁻¹[…].
        private static MathNode LInverse(MathNode argument) => new MathNode.Function(InverseLaplaceSign, argument, FunctionBrackets.Curly);

        // P_k(s) = Σ_j x⁽ʲ⁾(0⁺)·s^(k−1−j): what ℒ[x⁽ᵏ⁾] subtracts from sᵏX(s).
        private ParamPolynomial InitialPart(int order) =>
            ParamPolynomial.FromAscending(Enumerable.Range(0, order).Select(power => conditions[order - 1 - power]));

        // Wielomian charakterystyczny.
        private ParamPolynomial Characteristic() => ParamPolynomial.FromAscending(ode.Coefficients);

        // X(s) z równania i warunków.
        public RationalFunction Transform()
        {
            // Transformata wymuszenia.
            RationalFunction right = ode.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
            // Dla każdego rzędu…
            for (int k = 1; k <= ode.Order; k++)
            {
                // …warunki początkowe razy współczynnik.
                right += (InitialPart(k) * ode.Coefficients[k]).ToRational();
            }

            // Dzielimy przez wielomian charakterystyczny.
            return right / Characteristic().ToRational();
        }

        // q = outside² · inside, with every square factor of single terms taken out: ω²(1 − ζ²) → ω, 1 − ζ²; (4km − b²)/(4m²) → 1/(2m), 4km − b²; k/m → 1, k/m.
        public static (RationalFunction Outside, RationalFunction Inside) RootParts(RationalFunction square)
        {
            // Licznik.
            (Polynomial topOut, Polynomial topIn) = SquarePart(square.Numerator);
            // Mianownik.
            (Polynomial bottomOut, Polynomial bottomIn) = SquarePart(square.Denominator);
            // Wynik.
            return (new RationalFunction(topOut, bottomOut), new RationalFunction(topIn, bottomIn));
        }

        // Kwadrat do wyciągnięcia spod pierwiastka.
        private static (Polynomial Outside, Polynomial Inside) SquarePart(Polynomial polynomial)
        {
            // Część jednomianowa.
            Monomial content = polynomial.MonomialContent;
            // Potęgi parzyste na zewnątrz.
            Monomial outside = Monomial.FromFactors(content.Factors.Where(f => f.Exponent >= 2).Select(f => (f.Symbol, f.Exponent / 2)));
            // Jako wielomian.
            Polynomial outsidePolynomial = Polynomial.FromTerms([(outside, BigRational.One)]);
            // Kwadrat.
            Polynomial square = outsidePolynomial * outsidePolynomial;
            // Część liczbowa.
            BigRational numeric = polynomial.NumericContent;
            // Pierwiastek z licznika.
            BigInteger whole = IntegerRoot(numeric.Numerator);
            // Pierwiastek z mianownika.
            BigInteger part = IntegerRoot(numeric.Denominator);
            // Kwadrat dokładny…
            BigRational scale = whole * whole == numeric.Numerator && part * part == numeric.Denominator ? new BigRational(whole, part) : BigRational.One;
            // Wnętrze.
            Polynomial inside = Polynomial.TryDivideExact(polynomial, square * (scale * scale), out Polynomial? quotient) ? quotient : polynomial;
            // Wynik.
            return (Polynomial.TryDivideExact(polynomial, square * (scale * scale), out _) ? outsidePolynomial * scale : Polynomial.One, inside);
        }

        // Całkowity pierwiastek kwadratowy (metoda Newtona).
        private static BigInteger IntegerRoot(BigInteger n)
        {
            // Start.
            BigInteger x = BigInteger.Abs(n);
            // Przybliżenie.
            BigInteger y = (x + 1) / 2;
            // Dopóki maleje…
            while (y < x)
            {
                // …dalej…
                x = y;
                // …krok Newtona.
                y = (x + (BigInteger.Abs(n) / x)) / 2;
            }

            // Wynik.
            return x;
        }

        // Krok „Dane”.
        public SolutionStep GivenStep(int number, IReadOnlyList<MathNode> assumptions, IReadOnlyList<(Symbol Root, RationalFunction Square)> roots)
        {
            // Równanie, tak jak je wpisano.
            var formulas = new List<MathNode> { typed.ToMathNode() };
            // Dla każdego warunku…
            for (int k = 0; k < ode.Order; k++)
            {
                // …wzór.
                formulas.Add(MathNode.EquationOf(Condition(k), ParamValue.Signed(conditions[k])));
            }

            // x(t) = ?
            formulas.Add(MathNode.EquationOf(UnknownOfTime(), new MathNode.Text("?")));
            // Opis.
            RichTextBuilder body = new RichTextBuilder()
                .AddText($"Równanie liniowe rzędu {ode.Order} o stałych współczynnikach i warunki początkowe. Szukamy ")
                .AddMath(UnknownOfTime())
                .AddText(" dla t ≥ 0.");
            // Są niepodane warunki…
            if (notGiven.Count > 0)
            {
                // The values nobody typed are an assumption, not data: say so.
                body.AddText(notGiven.Count == 1 ? " Warunku " : " Warunków ");
                // …lista…
                for (int i = 0; i < notGiven.Count; i++)
                {
                    // …kolejny…
                    body.AddText(i == 0 ? "" : i == notGiven.Count - 1 ? " i " : ", ").AddMath(Condition(notGiven[i]));
                }

                // …przyjmujemy 0.
                body.AddText(" nie podano, więc przyjmujemy " + (notGiven.Count == 1 ? "go" : "je") + " równe 0.");
            }
            // Parametry.
            ImmutableArray<string> parameters = [.. ode.Parameters.Union(conditions.SelectMany(ParamValue.Names)).Distinct().Order(StringComparer.Ordinal)];
            // Są…
            if (!parameters.IsEmpty)
            {
                // …opis.
                body.AddText((parameters.Length == 1 ? " Parametr " : " Parametry ") + string.Join(", ", parameters)
                    + (parameters.Length == 1 ? " jest stałą" : " są stałymi") + ".");
            }

            // Dla każdego nowego symbolu…
            foreach ((Symbol root, RationalFunction square) in roots)
            {
                // ω² = k/m: the new symbol, its value with the root sign and the case it assumes.
                (RationalFunction outside, RationalFunction inside) = RootParts(square);
                // …√…
                MathNode rootNode = new MathNode.Root(ParamValue.Node(inside));
                // …wartość…
                MathNode value = ParamValue.IsOne(outside) ? rootNode
                    : outside.Numerator == Polynomial.One ? new MathNode.Fraction(rootNode, ParamValue.Node(RationalFunction.FromPolynomial(outside.Denominator)))
                    : MathNode.ProductOf(ParamValue.Factor(outside), rootNode);
                // …opis.
                body.AddText(" Oznaczmy ")
                    .AddMath(MathNode.EquationOf(LinearOde.SymbolOf(root.Name), value))
                    .AddText(" (zakładamy ")
                    .AddMath(MathNode.RowOf(ParamValue.Node(inside), new MathNode.Text(">"), new MathNode.Number(BigRational.Zero)))
                    .AddText(", czyli drgania).");
            }

            // Są założenia…
            if (assumptions.Count > 0)
            {
                // Each divisor of the solution, named: the result holds only where none of them is zero.
                body.AddText(" Zakładamy: ");
                // …lista…
                for (int i = 0; i < assumptions.Count; i++)
                {
                    // …kolejne.
                    body.AddText(i == 0 ? "" : ", ").AddMath(assumptions[i]);
                }

                // Kropka.
                body.AddText(".");
            }

            // Krok.
            return new SolutionStep(number, "Dane", "dane", body.Build(), formulas);
        }

        // Krok z transformatami elementów.
        public SolutionStep ElementsStep(int number)
        {
            // Tożsamości.
            var formulas = new List<MathNode>(ode.Identities);
            // Numery wzorów z tablicy.
            var tables = new SortedSet<int>();
            // Dla każdej pochodnej…
            foreach (int order in ode.Left.Concat(ode.Right).Where(t => t.IsUnknown).Select(t => t.Order).Distinct().OrderDescending())
            {
                // …jej transformata.
                formulas.Add(UnknownElement(order));
            }

            // Widziane sygnały.
            var seen = new HashSet<ParamTimeTerm>();
            // Dla każdego znanego sygnału, tak jak go wpisano…
            foreach (OdeTerm term in typed.Left.Concat(typed.Right).Where(t => !t.IsUnknown))
            {
                // …bez współczynnika…
                ParamTimeTerm known = Magnitude(term.KnownWithCoefficient!);
                // …nowy…
                if (seen.Add(known))
                {
                    // tⁿ·sin, tⁿ·cos: the denominator stays a power of the square, ((s − σ)² + ω²)ⁿ⁺¹, as in the table (T13, T14).
                    MathNode transform = known.Shape != TimeShape.Plain && known.Power > 0
                        ? new MathNode.Fraction(SDisplay.Polynomial(known.TransformNumerator()), new MathNode.Power(new MathNode.Group(SquareDenominator(known.Rate, known.Frequency)), new MathNode.Number(known.Power + 1)))
                        : DisplayBuilder.FromRational(known.ToLaplace());
                    // …numer pozycji tablicy…
                    int table = TableNumber(known.Shape, known.Power, known.Rate.IsZero);
                    // …wzór z tablicy z jej pozycją…
                    formulas.Add(MathNode.RowOf(MathNode.EquationOf(L(TimeDisplay.Magnitude(known)), transform), new MathNode.Text($"  (T{table.ToString(CultureInfo.InvariantCulture)})")));
                    // …zapamiętany.
                    tables.Add(table);
                }
            }

            // Opis.
            RichTextBuilder body = new();
            // Są tożsamości…
            if (!ode.Identities.IsEmpty)
            {
                // …opis.
                body.AddText("Iloczyn funkcji trygonometrycznych zamieniamy na sumę wzorami na iloczyn: sin α·cos β = ½[sin(α + β) + sin(α − β)], sin α·sin β = ½[cos(α − β) − cos(α + β)], cos α·cos β = ½[cos(α − β) + cos(α + β)]. ");
            }

            // Twierdzenie o pochodnej (W5).
            body
                .AddText("Transformata pochodnej (W5): ")
                .AddMath(MathNode.EquationOf(L(new MathNode.Derivative(ode.UnknownSymbol, 1)), MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(SDisplay.S, X)), MathNode.Minus(Condition(0)))));
            // Wyższe rzędy…
            if (ode.Order > 1)
            {
                // …dopisek.
                body.AddText(", dla wyższych rzędów każdy warunek początkowy odejmujemy z kolejną niższą potęgą s");
            }

            // Pozycje tablicy…
            if (tables.Count > 0)
            {
                // …lista.
                body.AddText("; funkcje znane z tablicy: " + string.Join(", ", tables.Select(t => "T" + t.ToString(CultureInfo.InvariantCulture))));
            }

            // Kropka.
            body.AddText(".");
            // Krok.
            return new SolutionStep(number, "Rozpiszemy każdy element po kolei", "W5", body.Build(), formulas);
        }

        // ℒ[x″(t)] = s²X(s) − s·x(0⁺) − x′(0⁺) = s²X(s) − 2s − 4.
        private MathNode UnknownElement(int order)
        {
            // Rząd 0…
            if (order == 0)
            {
                // …ℒ[x] = X(s).
                return MathNode.EquationOf(L(OfTime(0)), X);
            }

            // sᵏX(s).
            MathNode lead = MathNode.ProductOf(SDisplay.PowerOfS(order), X);
            // Wzór ogólny.
            var general = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            // Dla każdego warunku…
            for (int j = 0; j < order; j++)
            {
                // …potęga s…
                int power = order - 1 - j;
                // …warunek…
                MathNode condition = Condition(j);
                // …odejmujemy.
                general.Add(MathNode.Minus(power == 0 ? condition : MathNode.ProductOf(SDisplay.PowerOfS(power), condition)));
            }

            // Wzór z podstawionymi wartościami.
            var substituted = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            // Wartości warunków, wyróżnione (to one są podstawione).
            substituted.AddRange(SDisplay.PolynomialTerms(InitialPart(order), negate: true).Select(t => t with { Node = new MathNode.Highlight(t.Node, HighlightKind.New) }));
            // Postać.
            MathNode substitutedNode = substituted.Count == 1 ? lead : MathNode.SumOf(substituted);
            // Równanie.
            return MathNode.EquationOf(L(OfTime(order)), MathNode.SumOf(general), substitutedNode);
        }

        // The transform of one typed term, without its sign: s²X(s) − 2s − 4, 4/s, 3(sX(s) − 1).
        private MathNode TermInS(OdeTerm term, bool grouped)
        {
            // Znany sygnał…
            if (term.Known is not null)
            {
                // …jego transformata.
                return DisplayBuilder.FromRational(Magnitude(term.KnownWithCoefficient!).ToLaplace());
            }

            // sᵏX(s).
            MathNode lead = term.Order == 0 ? X : MathNode.ProductOf(SDisplay.PowerOfS(term.Order), X);
            // Części.
            var parts = new List<MathNode.SumTerm> { MathNode.Plus(lead) };
            // Pochodna…
            if (term.Order > 0)
            {
                // …warunki.
                parts.AddRange(SDisplay.PolynomialTerms(InitialPart(term.Order), negate: true));
            }

            // Wnętrze.
            MathNode inner = parts.Count == 1 ? lead : MathNode.SumOf(parts);
            // Moduł współczynnika.
            RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
            // Współczynnik 1…
            if (ParamValue.IsOne(magnitude))
            {
                // …bez mnożenia.
                return grouped && parts.Count > 1 ? new MathNode.Group(inner) : inner;
            }

            // Kilka części…
            if (parts.Count > 1)
            {
                // …współczynnik razy nawias.
                return MathNode.ProductOf(ParamValue.Factor(magnitude), new MathNode.Group(inner));
            }

            // LsI(s), not L(sI(s)).
            return inner is MathNode.Product product
                ? MathNode.ProductOf([ParamValue.Factor(magnitude), .. product.Factors])
                : MathNode.ProductOf(ParamValue.Factor(magnitude), inner);
        }

        // Strona równania w s.
        private MathNode SideInS(ImmutableArray<OdeTerm> terms)
        {
            // Pusta…
            if (terms.IsEmpty)
            {
                // …zero.
                return new MathNode.Number(BigRational.Zero);
            }

            // Części.
            var parts = new List<MathNode.SumTerm>();
            // Dla każdego wyrazu…
            foreach (OdeTerm term in terms)
            {
                // …znak…
                bool negative = ParamValue.IsNegative(term.Coefficient);
                // …transformata…
                MathNode node = TermInS(term, grouped: negative);
                // …dodatnia suma…
                if (!negative && node is MathNode.Sum sum)
                {
                    // …rozwijamy…
                    parts.AddRange(sum.Terms);
                }
                // …inaczej…
                else
                {
                    // …jeden składnik.
                    parts.Add(new MathNode.SumTerm(negative, node));
                }
            }

            // Postać.
            return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
        }

        // Krok „równanie w dziedzinie s”.
        public SolutionStep EquationInSStep(int number)
        {
            // Równanie.
            MathNode equation = MathNode.EquationOf(SideInS(ode.Left), SideInS(ode.Right));
            // Opis.
            RichText body = new RichTextBuilder().AddText("Podstawiamy transformaty do równania (transformata jest liniowa, W1):").Build();
            // Krok.
            return new SolutionStep(number, "Równanie w dziedzinie s", "W1", body, [equation]);
        }

        // Krok „wyznaczamy X(s)”.
        public SolutionStep TransformStep(int number, RationalFunction transform, ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors)
        {
            // Część od warunków.
            ParamPolynomial initial = ParamPolynomial.Zero;
            // Dla każdego rzędu…
            for (int k = 1; k <= ode.Order; k++)
            {
                // …dodajemy.
                initial += InitialPart(k) * ode.Coefficients[k];
            }

            // Wielomian charakterystyczny.
            ParamPolynomial characteristic = Characteristic();
            // Prawa strona.
            MathNode right = RightSide(initial, RationalFunction.One);
            // Wyrazy z X(s) po lewej, reszta po prawej; potem X(s) przed nawias.
            var formulas = new List<MathNode> { MathNode.EquationOf(XTerms(characteristic), right), MathNode.EquationOf(XTimes(characteristic), right) };
            // Mnożnik do całkowitych współczynników.
            RationalFunction multiplier = Multiplier(characteristic);
            // Nie 1…
            if (!ParamValue.IsOne(multiplier))
            {
                // As on paper: „mnożę obie strony przez 2”, so that the bracket has whole coefficients.
                formulas.Add(MathNode.EquationOf(XTimes(characteristic * multiplier), RightSide(initial, multiplier)));
            }

            // Dzielenie przez nawias.
            MathNode divided = new MathNode.Fraction(right, SDisplay.Polynomial(characteristic));
            // X(s) jako jeden ułamek.
            MathNode single = DisplayBuilder.FromRational(transform);
            // Postać z czynnikami.
            MathNode? factored = factors.Count == 0 ? null : SDisplay.Factored(numerator, constant, factors);
            // Łańcuch równości: podział, potem jeden ułamek (z czynnikami, gdy są)…
            var chain = new List<MathNode> { X };
            // …każda postać raz…
            foreach (MathNode? form in new[] { divided, factored ?? single })
            {
                // …nowa…
                if (form is not null && chain.Skip(1).All(seen => TextFormatter.Format(seen) != TextFormatter.Format(form)))
                {
                    // …dodana.
                    chain.Add(form);
                }
            }

            // Dzielenie i wynik.
            formulas.Add(MathNode.EquationOf(chain));
            // Opis.
            RichText body = new RichTextBuilder()
                .AddText("Wyrazy z ").AddMath(X).AddText(" zostawiamy po lewej stronie i wyłączamy ").AddMath(X)
                .AddText(" przed nawias, resztę przenosimy na prawą stronę.")
                .AddText(ParamValue.IsOne(multiplier) ? "" : $" Mnożymy obie strony przez {ParamValue.AsNumber(multiplier)}, żeby pozbyć się ułamków w nawiasie.")
                .AddText(" Dzielimy przez nawias i sprowadzamy do jednego ułamka.")
                .Build();
            // Krok.
            return new SolutionStep(number, $"Wyznaczamy {ode.TransformName}(s)", "algebra", body, formulas);
        }

        // The transforms of the right side and the initial values, all multiplied by the factor.
        private MathNode RightSide(ParamPolynomial initial, RationalFunction factor)
        {
            // Składniki.
            var right = new List<MathNode.SumTerm>();
            // Dla każdego wymuszenia…
            foreach (ParamTimeTerm term in ode.Forcing)
            {
                // …transformata.
                right.Add(new MathNode.SumTerm(ParamValue.IsNegative(term.Coefficient), DisplayBuilder.FromRational(Magnitude(term).ToLaplace() * factor)));
            }

            // Część od warunków.
            right.AddRange(SDisplay.PolynomialTerms(initial * factor, negate: false));
            // Postać…
            return right.Count switch
            {
                // …pusta: 0…
                0 => new MathNode.Number(BigRational.Zero),
                // …jeden dodatni…
                1 when !right[0].Negative => right[0].Node,
                // …suma.
                _ => MathNode.SumOf(right),
            };
        }

        // Krok rozkładu na ułamki proste.
        public SolutionStep FractionsStep(int number, ParamPolynomial numerator, RationalFunction constant, IReadOnlyList<(ParamFactor Factor, int Power)> factors, List<ParamFraction> fractions)
        {
            // Wzory.
            var formulas = new List<MathNode>();
            // Opis.
            var body = new RichTextBuilder();
            // Jeden biegun wielokrotny.
            bool onePole = fractions.Count > 1 && factors.Count == 1 && !factors[0].Factor.IsQuadratic;
            // Tak…
            if (onePole)
            {
                // The numerator rewritten in powers of (s − p): (2s + 12)/(s + 2)² = (2(s + 2) + 8)/(s + 2)².
                RationalFunction pole = factors[0].Factor.Pole;
                // …potęga…
                int highest = factors[0].Power;
                // …licznik…
                ParamPolynomial top = numerator * constant.Inverse();
                // …zapis…
                var rewritten = new List<MathNode.SumTerm>();
                // …od najwyższej potęgi…
                for (int k = top.Degree; k >= 0; k--)
                {
                    // …współczynnik Taylora…
                    RationalFunction coefficient = Taylor(top, pole, k);
                    // …niezerowy…
                    if (!coefficient.IsZero)
                    {
                        // …moduł…
                        RationalFunction magnitude = ParamValue.Abs(coefficient);
                        // …wzór…
                        MathNode node = k == 0 ? ParamValue.Node(magnitude) : ParamValue.Times(magnitude, SDisplay.LinearPower(pole, k));
                        // …składnik.
                        rewritten.Add(new MathNode.SumTerm(ParamValue.IsNegative(coefficient), node));
                    }
                }

                // …wzór…
                formulas.Add(MathNode.EquationOf(X, new MathNode.Fraction(MathNode.SumOf(rewritten), SDisplay.LinearPower(pole, highest)), FractionsNode(fractions)));
                // …opis.
                body.AddText("Mianownik ma jeden biegun, więc licznik zapisujemy przez ")
                    .AddMath(SDisplay.Linear(pole))
                    .AddText(" i dzielimy wyraz po wyrazie.");
            }
            // Jeden ułamek…
            else if (fractions.Count == 1)
            {
                // …liniowy…
                if (!fractions[0].Factor.IsQuadratic)
                {
                    // …wzór…
                    formulas.Add(MathNode.EquationOf(X, FractionsNode(fractions)));
                    // …opis.
                    body.AddText("To jest już pozycja tablicy.");
                }
            }
            // Inaczej…
            else
            {
                // …metoda residuów.
                Residues(numerator * constant.Inverse(), factors, fractions, formulas, body);
            }

            // Są trójmiany…
            if (fractions.Any(t => t.Factor.IsQuadratic))
            {
                // …wspólny czynnik…
                RationalFunction scale = SharedOf(fractions) ?? RationalFunction.One;
                // …dla każdego…
                foreach (ParamFraction term in Scaled(fractions, scale).Where(t => t.Factor.IsQuadratic))
                {
                    // …dopełnienie do kwadratu.
                    formulas.Add(CompletedSquare(term));
                }

                // …opis…
                body.AddText((body.Build().Segments.IsEmpty ? "" : " ") + "Trójmian bez pierwiastków rzeczywistych dopełniamy do kwadratu, a licznik dzielimy na część z (s − σ) i stałą, żeby pasowały pozycje tablicy.");
                // …w potędze…
                if (fractions.Any(t => t.Factor.IsQuadratic && t.Power > 1))
                {
                    // …rezonans.
                    body.AddText(" Trójmian w kwadracie to rezonans: pasują pozycje T13 (t·sin ωt) i T17 (sin ωt − ωt·cos ωt).");
                }
            }

            // Krok.
            return new SolutionStep(number, $"{ode.TransformName}(s) jako suma prostych części", "ulamki", body.Build(), formulas);
        }

        // Krok transformaty odwrotnej.
        public SolutionStep InverseStep(int number, IReadOnlyList<(ParamFraction Fraction, IReadOnlyList<ParamTimeTerm> Original)> parts)
        {
            // Wzory.
            var formulas = new List<MathNode>();
            // Pozycje tablicy.
            var tables = new SortedSet<int>();
            // Czy przesunięcie.
            bool shifted = false;
            // Wspólny czynnik.
            RationalFunction? common = SharedOf([.. parts.Select(p => p.Fraction)]);
            // Jest…
            if (common is not null)
            {
                // The factor 1/(a² + ω²) stays before the parenthesis; the parts inside are inverted.
                parts = [.. parts.Select(p => (Scaled([p.Fraction], common)[0], (IReadOnlyList<ParamTimeTerm>)[.. p.Original.Select(t => t.WithCoefficient(t.Coefficient * common))]))];
            }

            // Dla każdej części…
            foreach ((ParamFraction term, IReadOnlyList<ParamTimeTerm> original) in parts)
            {
                // …czynnik…
                ParamFactor factor = term.Factor;
                // …liniowy…
                if (!factor.IsQuadratic)
                {
                    // …wzór…
                    formulas.Add(MathNode.EquationOf(LInverse(SingleFraction(term)), TimeDisplay.Sum(original)));
                    // …tablica…
                    tables.Add(TableNumber(TimeShape.Plain, term.Power - 1, factor.Pole.IsZero));
                    // …dalej.
                    continue;
                }

                // …trójmian w potędze…
                if (term.Power > 1)
                {
                    // …przesunięcie…
                    shifted |= !factor.Pole.IsZero;
                    // …wzory…
                    formulas.AddRange(RepeatedPairInverse(term, original, tables));
                    // …dalej.
                    continue;
                }

                // …części cos i sin…
                (RationalFunction cosine, RationalFunction sine) = SquareParts(term);
                // …mianownik…
                MathNode square = SquareDenominator(factor.Pole, factor.Omega);
                // …cos…
                if (!cosine.IsZero)
                {
                    // …ułamek…
                    MathNode fraction = new MathNode.Fraction(SDisplay.Linear(factor.Pole), square);
                    // …wzór…
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(cosine, fraction)), TimeDisplay.Sum([new ParamTimeTerm(cosine, 0, factor.Pole, TimeShape.Cosine, factor.Omega)])));
                    // …tablica.
                    tables.Add(factor.Pole.IsZero ? 8 : 10);
                }

                // …sin…
                if (!sine.IsZero)
                {
                    // …ułamek…
                    MathNode fraction = new MathNode.Fraction(ParamValue.Node(factor.Omega), square);
                    // …wzór…
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(sine, fraction)), TimeDisplay.Sum([new ParamTimeTerm(sine, 0, factor.Pole, TimeShape.Sine, factor.Omega)])));
                    // …tablica.
                    tables.Add(factor.Pole.IsZero ? 7 : 9);
                }
            }

            // Lista pozycji.
            string list = string.Join(", ", tables.Select(t => "T" + t.ToString(CultureInfo.InvariantCulture)));
            // Przesunięcie.
            shifted |= tables.Any(t => t is 9 or 10);
            // Opis.
            var text = new RichTextBuilder()
                .AddText("Każdą część odwracamy z tablicy (" + list + ")" + (shifted ? "; przy (s − σ) działa przesunięcie w s, W2: ℒ⁻¹[F(s − σ)] = e^(σt)·f(t)." : "."));
            // Wspólny czynnik…
            if (common is not null)
            {
                // …dopisek.
                text.AddText(" Wspólny czynnik ").AddMath(TimeDisplay.Reciprocal(common)).AddText(" zostaje przed nawiasem, odwracamy części w nawiasie (transformata jest liniowa, W1).");
            }

            // Opis.
            RichText body = text.Build();
            // Krok.
            return new SolutionStep(number, "Transformata odwrotna każdej części", "tablica", body, formulas);
        }

        // Krok wyniku.
        public SolutionStep ResultStep(int number, ImmutableArray<ParamTimeTerm> result)
        {
            // Rozpisany.
            MathNode expanded = TimeDisplay.Sum(result);
            // Zwinięty.
            MathNode? folded = TimeDisplay.Folded(result);
            // Ze wspólnym czynnikiem.
            MathNode? shared = folded is null ? TimeDisplay.Shared(result) : null;
            // Wzór zależnie od postaci…
            MathNode formula = (folded, shared) switch
            {
                // …zwinięty…
                (not null, _) => MathNode.EquationOf(UnknownOfTime(), expanded, new MathNode.Boxed(folded)),
                // …wspólny…
                (_, not null) => MathNode.EquationOf(UnknownOfTime(), new MathNode.Boxed(shared)),
                // …rozpisany.
                _ => MathNode.EquationOf(UnknownOfTime(), new MathNode.Boxed(expanded)),
            };
            // Opis…
            string how = (folded, shared) switch
            {
                // …zwinięty…
                (not null, _) => " i wyłączamy wspólny czynnik",
                // …wspólny…
                (_, not null) => "; wspólny czynnik zostaje przed nawiasem",
                // …rozpisany.
                _ => "",
            };
            // Opis.
            RichText body = new RichTextBuilder()
                .AddText("Dodajemy części" + how + ". Wynik dla t ≥ 0:")
                .Build();
            // Krok.
            return new SolutionStep(number, "Wynik", "wynik", body, [formula]);
        }

        // Krok sprawdzenia: warunki, równanie i transformata.
        public (SolutionStep Step, List<string> Verified, List<string> Warnings) CheckStep(int number, ImmutableArray<ParamTimeTerm> result, RationalFunction transform)
        {
            // Wzory.
            var formulas = new List<MathNode>();
            // Ostrzeżenia.
            var warnings = new List<string>();
            // Co się zgadza.
            var verified = new List<string>();
            // Czy warunki się zgadzają.
            bool conditionsAgree = true;
            // Czy pochodną rozpisano regułą iloczynu.
            bool productRule = false;
            // Pochodne wyniku od rzędu 0 do najwyższego, liczone raz (LRR-022).
            ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives(result, typed.Order);
            // Dla każdego rzędu…
            for (int k = 0; k < typed.Order; k++)
            {
                // …pochodna…
                ImmutableArray<ParamTimeTerm> derivative = derivatives[k];
                // …wartość w 0…
                RationalFunction value = TimeCalculus.ValueAtZero(derivative);
                // …porównanie…
                conditionsAgree &= value == conditions[k];
                // …pochodna…
                if (k > 0)
                {
                    // …poprzednia pochodna (dla k = 1 sam wynik)…
                    ImmutableArray<ParamTimeTerm> previous = derivatives[k - 1];
                    // …rozpisana regułą iloczynu, gdy jest czynnik tⁿ…
                    ImmutableArray<ParamTimeTerm> expanded = TimeCalculus.ProductRule(previous);
                    // …strony wzoru…
                    var chain = new List<MathNode> { new MathNode.Evaluated(new MathNode.Derivative(ode.UnknownSymbol, k), Time) };
                    // …rozpisanie, gdy coś wnosi…
                    if (previous.Any(term => term.Power > 0) && expanded.Length != derivative.Length)
                    {
                        // …reguła iloczynu.
                        chain.Add(TimeDisplay.Sum(expanded));
                        // Zapamiętujemy, że była reguła iloczynu.
                        productRule = true;
                    }

                    // …uproszczona pochodna…
                    chain.Add(TimeDisplay.Sum(derivative));
                    // …jej wzór.
                    formulas.Add(MathNode.EquationOf(chain));
                }

                // …składniki w 0…
                List<MathNode.SumTerm> atZero = [.. derivative.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine)
                    .Select(t => new MathNode.SumTerm(ParamValue.IsNegative(t.Coefficient), ParamValue.Factor(ParamValue.Abs(t.Coefficient))))];
                // …strony…
                var sides = new List<MathNode> { Condition(k) };
                // …kilka…
                if (atZero.Count > 1)
                {
                    // …suma.
                    sides.Add(MathNode.SumOf(atZero));
                }

                // …wartość…
                sides.Add(ParamValue.Signed(value));
                // …zgodność tego warunku…
                bool agrees = value == conditions[k];
                // …równanie z dopiskiem, gdy warunek był podany (podany warunek porównujemy, niepodany tylko liczymy).
                formulas.Add(notGiven.Contains(k)
                    ? MathNode.EquationOf(sides)
                    : MathNode.RowOf(MathNode.EquationOf(sides), new MathNode.Text(agrees ? "  — zgodne z warunkiem początkowym" : "  — niezgodne z warunkiem początkowym")));
            }

            // Zgodne…
            if (conditionsAgree)
            {
                // …zapisujemy.
                verified.Add("warunki początkowe");
            }
            // Inaczej…
            else
            {
                // …ostrzeżenie.
                warnings.Add("Wynik nie spełnia warunków początkowych: to błąd programu, zgłoś go.");
            }

            // Lewa strona.
            var residual = new List<ParamTimeTerm>();
            // Dla każdego rzędu…
            for (int k = 0; k <= typed.Order; k++)
            {
                // …pochodna razy współczynnik.
                residual.AddRange(derivatives[k].Select(t => t.WithCoefficient(t.Coefficient * typed.Coefficients[k])));
            }

            // Tożsamość dla każdego t (LRR-008).
            bool equationHolds = OdeSubstitution.Residual(typed, derivatives).IsEmpty;

            // The substitution as in the classes: the highest derivative, then the left side simplified, equal to the right side.
            ImmutableArray<ParamTimeTerm> highest = derivatives[typed.Order];
            // Najwyższa pochodna.
            formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(new MathNode.Derivative(ode.UnknownSymbol, typed.Order), Time), TimeDisplay.Sum(highest)));
            // Lewa strona uproszczona.
            MathNode leftSide = TimeDisplay.Sum(TimeCalculus.Combine(residual));
            // Podstawienie.
            List<MathNode.SumTerm> substituted = [.. Enumerable.Range(0, typed.Order + 1).Reverse()
                .Where(k => !typed.Coefficients[k].IsZero)
                .Select(k => ParamValue.Term(typed.Coefficients[k], new MathNode.Evaluated(k == 0 ? ode.UnknownSymbol : new MathNode.Derivative(ode.UnknownSymbol, k), Time)))];
            // Lewa.
            MathNode lhs = substituted is [{ Negative: false } one] ? one.Node : MathNode.SumOf(substituted);
            // Prawa.
            MathNode rightSide = TimeDisplay.Sum(typed.Forcing);
            // Wzór.
            formulas.Add(equationHolds && leftSide == rightSide
                ? MathNode.EquationOf(lhs, leftSide)
                : MathNode.EquationOf(lhs, leftSide, rightSide));
            // Zgodne…
            if (equationHolds)
            {
                // …zapisujemy.
                verified.Add("podstawienie do równania");
            }
            // Inaczej…
            else
            {
                // …ostrzeżenie.
                warnings.Add("Wynik po podstawieniu nie spełnia równania: to błąd programu, zgłoś go.");
            }

            // Transformata wyniku.
            RationalFunction back = result.Aggregate(RationalFunction.Zero, (sum, t) => sum + t.ToLaplace());
            // Czy równa X(s).
            bool transformAgrees = Surds.Reduce(back - transform).IsZero;
            // Tak…
            if (transformAgrees)
            {
                // …zapisujemy.
                verified.Add("transformata wyniku");
            }

            // Opis.
            RichText body = new RichTextBuilder()
                .AddText(conditionsAgree
                    ? "Podstawiamy t = 0⁺ do wyniku i do jego pochodnych: zgodne z warunkami początkowymi. "
                    : "Warunki początkowe się nie zgadzają. ")
                .AddText(productRule ? "Pochodną iloczynu liczymy regułą (f·g)′ = f′·g + f·g′, np. (t·e^(at))′ = e^(at) + a·t·e^(at). " : "")
                .AddText(equationHolds
                    ? $"Po podstawieniu {ode.Unknown}(t) i pochodnych do równania lewa strona jest równa prawej dla każdego t ≥ 0. "
                    : "Podstawienie do równania się nie zgadza. ")
                .AddText(transformAgrees ? $"Transformata wyniku jest równa {ode.TransformName}(s)." : "")
                .Build();
            // Krok: przy niezgodności werdykt „niezgodne”, więc wynik nie jest pokazany (LRR-007).
            return (conditionsAgree && equationHolds
                ? new SolutionStep(number, "Sprawdzenie", "sprawdzenie", body, formulas)
                : new SolutionStep(number, "Sprawdzenie", "sprawdzenie", body, formulas, kind: StepKind.Check, verdict: "niezgodne z warunkami początkowymi albo z równaniem: to błąd programu"), verified, warnings);
        }

        // Wyrazy z X(s): s²X(s) + 4sX(s) + 4X(s).
        private MathNode XTerms(ParamPolynomial polynomial)
        {
            // Składniki od najwyższej potęgi.
            List<MathNode.SumTerm> terms = [.. Enumerable.Range(0, polynomial.Degree + 1).Reverse()
                .Where(k => !polynomial[k].IsZero)
                .Select(k => new MathNode.SumTerm(ParamValue.IsNegative(polynomial[k]), Flat([
                    .. ParamValue.IsOne(ParamValue.Abs(polynomial[k])) ? Array.Empty<MathNode>() : [ParamValue.Factor(ParamValue.Abs(polynomial[k]))],
                    .. k == 0 ? Array.Empty<MathNode>() : [SDisplay.PowerOfS(k)],
                    X])))];
            // Jeden dodatni sam, inaczej suma.
            return terms is [{ Negative: false } one] ? one.Node : MathNode.SumOf(terms);
        }

        // Jeden czynnik sam, kilka jako iloczyn.
        private static MathNode Flat(MathNode[] factors) => factors.Length == 1 ? factors[0] : MathNode.ProductOf(factors);

        // X(s)·(wielomian).
        private MathNode XTimes(ParamPolynomial polynomial)
        {
            // Wzór.
            MathNode node = SDisplay.Polynomial(polynomial);
            // Iloczyn.
            return MathNode.ProductOf(X, node is MathNode.Sum ? new MathNode.Group(node) : node);
        }

        // The least common multiple of the denominators of numeric coefficients (1 when they are whole or have parameters).
        private static RationalFunction Multiplier(ParamPolynomial polynomial)
        {
            // Z parametrami…
            if (!polynomial.IsNumeric)
            {
                // …1.
                return RationalFunction.One;
            }

            // NWW.
            System.Numerics.BigInteger lcm = System.Numerics.BigInteger.One;
            // Dla każdego współczynnika…
            foreach (BigRational c in polynomial.ToNumeric().Coefficients)
            {
                // …NWW mianowników.
                lcm = lcm / System.Numerics.BigInteger.GreatestCommonDivisor(lcm, c.Denominator) * c.Denominator;
            }

            // Mnożnik.
            return ParamValue.Of(new BigRational(lcm));
        }

        // Names of the constants: A…Z, then A₁…Z₁, A₂… (a long decomposition does not run out of letters, LRR-020); enough for
        // count constants even when the names of the task are left out.
        private static IEnumerable<string> ConstantNames(int count)
        {
            // Kolejne rundy alfabetu…
            for (int round = 0; round <= (count / 20) + 1; round++)
            {
                // …każda litera…
                for (char letter = 'A'; letter <= 'Z'; letter++)
                {
                    // …bez indeksu w pierwszej rundzie, potem z indeksem dolnym.
                    yield return round == 0 ? letter.ToString() : letter + string.Concat(round.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));
                }
            }
        }

        // As on the classes: the form with letters (A/s + B/s² + C/(s + 4/3)), every letter by the residue formula with the
        // substitution shown, then the sum with the values. Quadratic factors get (Ds + E) and are found by comparing numerators.
        private void Residues(ParamPolynomial top, IReadOnlyList<(ParamFactor Factor, int Power)> factors, List<ParamFraction> fractions, List<MathNode> formulas, RichTextBuilder body)
        {
            // Wolne litery na stałe.
            Queue<string> letters = new(ConstantNames(factors.Sum(f => f.Power * (f.Factor.IsQuadratic ? 2 : 1))).Where(l => !ode.Parameters.Contains(l) && l != ode.TransformName && l != "X"));
            // Postać z literami.
            var form = new List<MathNode.SumTerm>();
            // Wyliczone stałe.
            var computed = new List<MathNode>();
            // Bieguny i krotności.
            var poles = new List<(MathNode Pole, string Multiplicity)>();
            // Stałe z porównania.
            var compared = new List<MathNode>();
            // Dla każdego czynnika…
            foreach ((ParamFactor factor, int power) in factors)
            {
                // …trójmian…
                if (factor.IsQuadratic)
                {
                    // …dla każdej potęgi…
                    for (int j = 1; j <= power; j++)
                    {
                        // …litera D…
                        string d = letters.Dequeue();
                        // …litera E…
                        string e = letters.Dequeue();
                        // …mianownik…
                        MathNode bottom = SDisplay.Polynomial(factor.Base);
                        // …z potęgą…
                        MathNode denominator = j == 1 ? bottom : new MathNode.Power(new MathNode.Group(bottom), new MathNode.Number(j));
                        // …(Ds + E)/…
                        form.Add(MathNode.Plus(new MathNode.Fraction(MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol(d), SDisplay.S)), MathNode.Plus(new MathNode.Symbol(e))), denominator)));
                        // …znaleziony licznik…
                        ParamPolynomial found = fractions.FirstOrDefault(f => f.Factor == factor && f.Power == j)?.Numerator ?? ParamPolynomial.Zero;
                        // …D…
                        compared.Add(MathNode.EquationOf(new MathNode.Symbol(d), ParamValue.Signed(found[1])));
                        // …E.
                        compared.Add(MathNode.EquationOf(new MathNode.Symbol(e), ParamValue.Signed(found[0])));
                    }

                    // …dalej.
                    continue;
                }

                // Biegun.
                RationalFunction pole = factor.Pole;
                // Pozostałe czynniki.
                ParamPolynomial others = factors.Where(f => f.Factor != factor).Aggregate(ParamPolynomial.One, (product, f) => product * f.Factor.Base.Pow(f.Power));
                // Ich pochodna.
                ParamPolynomial derivativeOfOthers = others.Derivative();
                // Biegun i krotność.
                poles.Add((MathNode.EquationOf(SDisplay.S, ParamValue.Signed(pole)), power == 1 ? "pojedynczy" : power == 2 ? "podwójny" : $"{power}-krotny"));
                // Litery bieguna.
                var lettersOfPole = new List<string>();
                // Dla każdej potęgi…
                for (int j = 1; j <= power; j++)
                {
                    // …litera…
                    lettersOfPole.Add(letters.Dequeue());
                    // …ułamek.
                    form.Add(MathNode.Plus(new MathNode.Fraction(new MathNode.Symbol(lettersOfPole[^1]), SDisplay.LinearPower(pole, j))));
                }

                // (s − p)ᵐ·X(s) = top/others; its n-th derivative is numₙ/othersⁿ⁺¹ with numₙ₊₁ = numₙ′·others − (n + 1)·numₙ·others′.
                MathNode covered = power == 1 && pole.IsZero ? MathNode.ProductOf(SDisplay.S, X) : MathNode.ProductOf(Grouped(SDisplay.LinearPower(pole, power)), X);
                // Po skróceniu.
                MathNode reduced = Over(top, factors, factor, 1);
                // Licznik bieżący.
                ParamPolynomial current = top;
                // Silnia.
                RationalFunction factorial = RationalFunction.One;
                // Dla każdej pochodnej…
                for (int n = 0; n < power; n++)
                {
                    // …nie pierwsza…
                    if (n > 0)
                    {
                        // …następny licznik…
                        current = (current.Derivative() * others) - (current * derivativeOfOthers * ParamValue.Of(new BigRational(n)));
                        // …silnia.
                        factorial *= ParamValue.Of(new BigRational(n));
                    }

                    // …wartość residuum…
                    RationalFunction value = Surds.Reduce(current.Evaluate(pole) / (others.Pow(n + 1).Evaluate(pole) * factorial));
                    // …oczekiwana…
                    RationalFunction expected = fractions.FirstOrDefault(f => f.Factor == factor && f.Power == power - n)?.Numerator[0] ?? RationalFunction.Zero;
                    // …niezgodna…
                    if (!Surds.Reduce(value - expected).IsZero)
                    {
                        // …błąd programu.
                        throw new InvalidOperationException("The residue disagrees with the partial fractions.");
                    }

                    // …punkt…
                    MathNode point = ParamValue.Signed(pole);
                    // …litera…
                    MathNode letter = new MathNode.Symbol(lettersOfPole[power - n - 1]);
                    // …strony…
                    var sides = new List<MathNode> { letter };
                    // …funkcja lokalna: 1/n!…
                    MathNode Scaled(MathNode node) => n < 2 ? node : MathNode.ProductOf(new MathNode.Fraction(new MathNode.Number(BigRational.One), new MathNode.Symbol($"{n}!")), node);
                    // …przed skróceniem…
                    sides.Add(Scaled(new MathNode.Evaluated(OfDerivative(n, covered), point, SDisplay.S)));
                    // …po skróceniu…
                    if (!others.Equals(ParamPolynomial.One) || n > 0)
                    {
                        // …wzór…
                        sides.Add(Scaled(new MathNode.Evaluated(OfDerivative(n, reduced), point, SDisplay.S)));
                    }

                    // …pochodna…
                    if (n > 0)
                    {
                        // …wynik pochodnej…
                        sides.Add(Scaled(new MathNode.Evaluated(Over(current, factors, factor, n + 1), point, SDisplay.S)));
                    }

                    // …wartość…
                    sides.Add(ParamValue.Signed(value));
                    // …równanie.
                    computed.Add(MathNode.EquationOf(sides));
                }
            }

            // X(s) z literami.
            formulas.Add(MathNode.EquationOf(X, Over(top, factors, null, 1), MathNode.SumOf(form)));
            // Wyliczone.
            formulas.AddRange(computed);
            // Porównane.
            formulas.AddRange(compared);
            // X(s) z wartościami.
            formulas.Add(MathNode.EquationOf(X, SharedOf(fractions) is { } shared
                ? MathNode.ProductOf(TimeDisplay.Reciprocal(shared), new MathNode.Group(FractionsNode(Scaled(fractions, shared))))
                : FractionsNode(fractions)));
            // Nazwa X(s).
            string x = ode.TransformName + "(s)";
            // Opis.
            body.AddText("Rozkładamy na ułamki proste. Bieguny: ");
            // Dla każdego bieguna…
            for (int i = 0; i < poles.Count; i++)
            {
                // …biegun i krotność.
                body.AddMath(poles[i].Pole).AddText($" ({poles[i].Multiplicity})" + (i < poles.Count - 1 ? ", " : ""));
            }

            // Metoda residuów.
            body.AddText("; biegun k-krotny daje k ułamków z kolejnymi potęgami. ")
                .AddText($"Stałe liczymy metodą residuów: mnożymy {x} przez czynnik bieguna (skraca się w mianowniku) i podstawiamy biegun. ")
                .AddText(HasMultiplePole(factors) ? "Przy biegunie wielokrotnym stałe przy niższych potęgach dają kolejne pochodne tego iloczynu (n-ta pochodna dzielona przez n!)." : "");
            // Są stałe z porównania…
            if (compared.Count > 0)
            {
                // …opis.
                body.AddText(" Stałe przy trójmianie (licznik Ds + E) wynikają z porównania współczynników liczników.");
            }
        }

        // top / Π factors (without the one taken out), every factor to its power times the multiplier: G/(s + 4/3), −G/(s + 4/3)².
        private static MathNode Over(ParamPolynomial top, IReadOnlyList<(ParamFactor Factor, int Power)> factors, ParamFactor? without, int multiplier)
        {
            // Pozostałe czynniki.
            List<(ParamFactor Factor, int Power)> rest = [.. factors.Where(f => f.Factor != without)];
            // Brak…
            if (rest.Count == 0)
            {
                // …sam licznik.
                return SDisplay.Polynomial(top);
            }

            // Czynniki mianownika.
            var nodes = new List<MathNode>();
            // Dla każdego…
            foreach ((ParamFactor factor, int power) in rest)
            {
                // …wzór…
                MathNode node = factor.IsQuadratic ? SDisplay.Polynomial(factor.Base) : SDisplay.Linear(factor.Pole);
                // …wykładnik…
                int exponent = power * multiplier;
                // …jedyny…
                bool alone = rest.Count == 1;
                // …w nawiasie…
                MathNode grouped = node is MathNode.Sum && (!alone || exponent > 1) ? new MathNode.Group(node) : node;
                // …z potęgą.
                nodes.Add(exponent == 1 ? grouped : new MathNode.Power(grouped, new MathNode.Number(exponent)));
            }

            // Licznik ujemny.
            bool negative = !top.IsZero && top.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
            // Bez znaku.
            ParamPolynomial shown = negative ? -top : top;
            // Licznik ułamkowy…
            if (shown.Degree == 0 && ParamValue.AsNumber(shown[0]) is { IsInteger: false } number)
            {
                // 1/2 over s(s + 1/3) is 1/(2s(s + 1/3)).
                nodes.Insert(0, new MathNode.Number(new BigRational(number.Denominator)));
                // …licznik całkowity.
                shown = ParamPolynomial.Constant(ParamValue.Of(new BigRational(number.Numerator)));
            }
            // Licznik z parametrem w mianowniku…
            else if (shown.Degree == 0 && shown[0].Denominator != Polynomial.One && !Surds.IsNumberWithRoots(shown[0].Numerator))
            {
                // A constant numerator E/L moves its denominator down: E/(Ls(s + R/L)), not (E/L)/(s(s + R/L)).
                nodes.Insert(0, ParamValue.Factor(new RationalFunction(shown[0].Denominator, Polynomial.One)));
                // …sam licznik.
                shown = ParamPolynomial.Constant(new RationalFunction(shown[0].Numerator, Polynomial.One));
            }

            // Ułamek.
            MathNode fraction = new MathNode.Fraction(SDisplay.Polynomial(shown), nodes.Count == 1 ? nodes[0] : MathNode.ProductOf(nodes));
            // Ze znakiem.
            return negative ? MathNode.Negate(fraction) : fraction;
        }

        // dⁿ/dsⁿ [expression] (the expression alone for n = 0).
        private static MathNode OfDerivative(int n, MathNode expression)
        {
            // Bez pochodnej…
            if (n == 0)
            {
                // …samo wyrażenie.
                return expression;
            }

            // d.
            MathNode d = new MathNode.Symbol("d");
            // dⁿ.
            MathNode top = n == 1 ? d : new MathNode.Power(d, new MathNode.Number(n));
            // dsⁿ.
            MathNode bottom = MathNode.ProductOf(d, n == 1 ? SDisplay.S : new MathNode.Power(SDisplay.S, new MathNode.Number(n)));
            // Wzór.
            return MathNode.ProductOf(new MathNode.Fraction(top, bottom), new MathNode.Group(expression));
        }

        // Czy jest biegun wielokrotny.
        private static bool HasMultiplePole(IReadOnlyList<(ParamFactor Factor, int Power)> factors) => factors.Any(f => !f.Factor.IsQuadratic && f.Power > 1);

        // Współczynnik razy ułamek, ze znakiem.
        private static MathNode Scaled(RationalFunction coefficient, MathNode fraction)
        {
            // Iloczyn modułu.
            MathNode product = ParamValue.Times(ParamValue.Abs(coefficient), fraction);
            // Ze znakiem.
            return ParamValue.IsNegative(coefficient) ? MathNode.Negate(product) : product;
        }

        // Suma w nawiasie.
        private static MathNode Grouped(MathNode node) => node is MathNode.Sum ? new MathNode.Group(node) : node;

        // Sygnał bez znaku.
        private static ParamTimeTerm Magnitude(ParamTimeTerm term) => term.WithCoefficient(ParamValue.Abs(term.Coefficient));

        // The k-th coefficient of the polynomial in powers of (s − p).
        private static RationalFunction Taylor(ParamPolynomial polynomial, RationalFunction pole, int k)
        {
            // Pochodna.
            ParamPolynomial derivative = polynomial;
            // Silnia.
            RationalFunction factorial = RationalFunction.One;
            // k razy…
            for (int i = 1; i <= k; i++)
            {
                // …pochodna…
                derivative = derivative.Derivative();
                // …silnia.
                factorial *= i;
            }

            // Współczynnik.
            return derivative.Evaluate(pole) / factorial;
        }

        // A/(s − p)ᵏ as one fraction with the sign in front.
        private static MathNode SingleFraction(ParamFraction term)
        {
            // A.
            RationalFunction a = term.Numerator[0];
            // Ułamek.
            MathNode fraction = LinearFraction(ParamValue.Abs(a), term.Factor.Pole, term.Power);
            // Ze znakiem.
            return ParamValue.IsNegative(a) ? MathNode.Negate(fraction) : fraction;
        }

        // A/(s − p)ᵏ for A > 0; a fractional A stands before the fraction: (7/2)·1/(s + 1/3), E/R · 1/s.
        private static MathNode LinearFraction(RationalFunction a, RationalFunction pole, int power)
        {
            // Mianownik.
            MathNode bottom = SDisplay.LinearPower(pole, power);
            // Całkowite A w liczniku, inne przed ułamkiem.
            return a.Denominator == Polynomial.One
                ? new MathNode.Fraction(ParamValue.Node(a), bottom)
                : MathNode.ProductOf(ParamValue.Factor(a), new MathNode.Fraction(new MathNode.Number(BigRational.One), bottom));
        }

        // The shared denominator of all the constants of the fractions (ParamValue.SharedDenominator), or null.
        private static RationalFunction? SharedOf(IReadOnlyList<ParamFraction> fractions) =>
            ParamValue.SharedDenominator(fractions.SelectMany(f => f.Numerator.Ascending));

        // Ułamki przemnożone.
        private static List<ParamFraction> Scaled(IEnumerable<ParamFraction> fractions, RationalFunction factor) =>
            [.. fractions.Select(f => f with { Numerator = f.Numerator * factor })];

        // Suma ułamków prostych jako wzór.
        private static MathNode FractionsNode(List<ParamFraction> fractions)
        {
            // Składniki.
            var parts = new List<MathNode.SumTerm>();
            // Dla każdego ułamka…
            foreach (ParamFraction term in fractions)
            {
                // …liniowy…
                if (!term.Factor.IsQuadratic)
                {
                    // One fraction as on paper: 9G/(16(s + 4/3)), E/(Rs).
                    RationalFunction a = ParamValue.Abs(term.Numerator[0]);
                    // …mianownik…
                    MathNode bottom = SDisplay.LinearPower(term.Factor.Pole, term.Power);
                    // …postać…
                    MathNode node = a.Denominator == Polynomial.One || !ParamValue.IsNumber(a) && Surds.IsNumberWithRoots(a.Numerator)
                        ? LinearFraction(a, term.Factor.Pole, term.Power)
                        : new MathNode.Fraction(
                            ParamValue.Node(new RationalFunction(a.Numerator, Polynomial.One)),
                            MathNode.ProductOf(ParamValue.Factor(new RationalFunction(a.Denominator, Polynomial.One)), Grouped(bottom)));
                    // …składnik.
                    parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(term.Numerator[0]), node));
                }
                // …trójmian…
                else
                {
                    // …znak…
                    bool negative = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
                    // …licznik…
                    MathNode top = SDisplay.Polynomial(negative ? -term.Numerator : term.Numerator);
                    // …mianownik…
                    MathNode bottom = SDisplay.Polynomial(term.Factor.Base);
                    // …potęga…
                    MathNode power = term.Power == 1 ? bottom : new MathNode.Power(new MathNode.Group(bottom), new MathNode.Number(term.Power));
                    // …składnik.
                    parts.Add(new MathNode.SumTerm(negative, new MathNode.Fraction(top, power)));
                }
            }

            // Postać.
            return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
        }

        // (s − σ)² + ω².
        private static MathNode SquareDenominator(RationalFunction sigma, RationalFunction omega)
        {
            // (s − σ)².
            MathNode square = sigma.IsZero ? SDisplay.PowerOfS(2) : new MathNode.Power(new MathNode.Group(SDisplay.Linear(sigma)), new MathNode.Number(2));
            // ω.
            MathNode omegaNode = ParamValue.Node(omega);
            // W nawiasie, gdy złożone.
            MathNode omegaBase = omegaNode is MathNode.Number or MathNode.Symbol ? omegaNode : new MathNode.Group(omegaNode);
            // ω².
            MathNode omegaSquared = new MathNode.Power(omegaBase, new MathNode.Number(2));
            // Suma.
            return MathNode.SumOf(MathNode.Plus(square), MathNode.Plus(omegaSquared));
        }

        // ((s − σ)² + ω²)ᵏ.
        private static MathNode SquarePower(ParamFactor factor, int power)
        {
            // Mianownik.
            MathNode square = SquareDenominator(factor.Pole, factor.Omega);
            // Z potęgą.
            return power == 1 ? square : new MathNode.Power(new MathNode.Group(square), new MathNode.Number(power));
        }

        // The parts of (B(s − σ) + C′)/((s − σ)² + ω²)² that are in the table: B/(2ω) · 2ω(s − σ)/(…)² (T13) and C′/(2ω³) · 2ω³/(…)² (T17).
        private static List<(RationalFunction Factor, MathNode Fraction, int Table)> RepeatedPairParts(ParamFraction term)
        {
            // Czynnik.
            ParamFactor factor = term.Factor;
            // B.
            RationalFunction b = term.Numerator[1];
            // C′.
            RationalFunction c = Surds.Reduce(term.Numerator[0] + (b * factor.Pole));
            // ω.
            RationalFunction omega = factor.Omega;
            // Mianownik.
            MathNode bottom = SquarePower(factor, 2);
            // Części.
            var parts = new List<(RationalFunction, MathNode, int)>();
            // B niezerowe…
            if (!b.IsZero)
            {
                // …2ω…
                RationalFunction two = ParamValue.Of(new BigRational(2)) * omega;
                // …pozycja T13.
                parts.Add((Surds.Reduce(b / two), new MathNode.Fraction(ParamValue.Times(two, Grouped(SDisplay.Linear(factor.Pole))), bottom), 13));
            }

            // C′ niezerowe…
            if (!c.IsZero)
            {
                // …2ω³…
                RationalFunction cube = Surds.Reduce(ParamValue.Of(new BigRational(2)) * omega * omega * omega);
                // …pozycja T17.
                parts.Add((Surds.Reduce(c / cube), new MathNode.Fraction(ParamValue.Node(cube), bottom), 17));
            }

            // Wynik.
            return parts;
        }

        // ℒ⁻¹ of a repeated pair: for the square by T13 and T17, for a higher power by comparing the numerators.
        private static List<MathNode> RepeatedPairInverse(ParamFraction term, IReadOnlyList<ParamTimeTerm> original, SortedSet<int> tables)
        {
            // Czynnik.
            ParamFactor factor = term.Factor;
            // Potęga wyższa niż 2…
            if (term.Power > 2)
            {
                // …T13…
                tables.Add(13);
                // …T14…
                tables.Add(14);
                // …cały ułamek…
                MathNode whole = new MathNode.Fraction(SDisplay.Polynomial(term.Numerator), SquarePower(factor, term.Power));
                // …wzór.
                return [MathNode.EquationOf(LInverse(whole), TimeDisplay.Sum(original))];
            }

            // Wzory.
            var formulas = new List<MathNode>();
            // Dla każdej części…
            foreach ((RationalFunction scale, MathNode fraction, int table) in RepeatedPairParts(term))
            {
                // …tablica…
                tables.Add(table);
                // …T13…
                if (table == 13)
                {
                    // …wzór…
                    formulas.Add(MathNode.EquationOf(LInverse(Scaled(scale, fraction)), TimeDisplay.Sum([new ParamTimeTerm(scale, 1, factor.Pole, TimeShape.Sine, factor.Omega)])));
                    // …dalej.
                    continue;
                }

                // …kształt T17…
                ImmutableArray<ParamTimeTerm> shape = [new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero, TimeShape.Sine, factor.Omega), new ParamTimeTerm(-factor.Omega, 1, RationalFunction.Zero, TimeShape.Cosine, factor.Omega)];
                // …czynniki…
                var factors = new List<MathNode>();
                // …moduł…
                RationalFunction magnitude = ParamValue.Abs(scale);
                // …nie 1…
                if (!ParamValue.IsOne(magnitude))
                {
                    // …dodajemy.
                    factors.Add(ParamValue.Factor(magnitude));
                }

                // …przesunięcie…
                if (!factor.Pole.IsZero)
                {
                    // …e^(σt).
                    factors.Add(TimeDisplay.Exponential(factor.Pole));
                }

                // …wnętrze…
                MathNode inner = TimeDisplay.Sum(shape);
                // …w nawiasie…
                factors.Add(factors.Count > 0 ? new MathNode.Group(inner) : inner);
                // …iloczyn…
                MathNode product = factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
                // …wzór.
                formulas.Add(MathNode.EquationOf(LInverse(Scaled(scale, fraction)), ParamValue.IsNegative(scale) ? MathNode.Negate(product) : product));
            }

            // Wynik.
            return formulas;
        }

        // (s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + ⅔ · 3/((s + 2)² + 3²).
        private static MathNode CompletedSquare(ParamFraction term)
        {
            // Czynnik.
            ParamFactor factor = term.Factor;
            // Potęga…
            if (term.Power > 1)
            {
                // (Bs + C)/(s² + 2s + 5)² = (B(s + 1) + C′)/((s + 1)² + 2²)², split into the entries T13 and T17.
                bool minus = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
                // …dany ułamek…
                MathNode given = new MathNode.Fraction(SDisplay.Polynomial(minus ? -term.Numerator : term.Numerator), new MathNode.Power(new MathNode.Group(SDisplay.Polynomial(factor.Base)), new MathNode.Number(term.Power)));
                // …ze znakiem…
                MathNode start = minus ? MathNode.Negate(given) : given;
                // …wyższa niż 2…
                if (term.Power > 2)
                {
                    // …tylko kwadrat.
                    return MathNode.EquationOf(start, new MathNode.Fraction(SDisplay.Polynomial(term.Numerator), SquarePower(factor, term.Power)));
                }

                // …części…
                List<MathNode.SumTerm> pieces = [.. RepeatedPairParts(term).Select(p => new MathNode.SumTerm(ParamValue.IsNegative(p.Factor), ParamValue.Times(ParamValue.Abs(p.Factor), p.Fraction)))];
                // …wzór.
                return MathNode.EquationOf(start, pieces is [{ Negative: false } one] ? one.Node : MathNode.SumOf(pieces));
            }

            // Części cos i sin.
            (RationalFunction cosine, RationalFunction sine) = SquareParts(term);
            // Mianownik.
            MathNode square = SquareDenominator(factor.Pole, factor.Omega);
            // Znak.
            bool negative = term.Numerator.Ascending.All(c => c.IsZero || ParamValue.IsNegative(c));
            // Ułamek.
            MathNode original = new MathNode.Fraction(SDisplay.Polynomial(negative ? -term.Numerator : term.Numerator), SDisplay.Polynomial(factor.Base));
            // Części.
            var parts = new List<MathNode.SumTerm>();
            // cos…
            if (!cosine.IsZero)
            {
                // …dodajemy.
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(cosine), ParamValue.Times(ParamValue.Abs(cosine), new MathNode.Fraction(SDisplay.Linear(factor.Pole), square))));
            }

            // sin…
            if (!sine.IsZero)
            {
                // …dodajemy.
                parts.Add(new MathNode.SumTerm(ParamValue.IsNegative(sine), ParamValue.Times(ParamValue.Abs(sine), new MathNode.Fraction(ParamValue.Node(factor.Omega), square))));
            }

            // Lewa.
            MathNode left = negative ? MathNode.Negate(original) : original;
            // Wzór.
            return MathNode.EquationOf(left, parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts));
        }

        // Numer pozycji tablicy transformat…
        private static int TableNumber(TimeShape shape, int power, bool rateIsZero) => (shape, power, rateIsZero) switch
        {
            // …1/s…
            (TimeShape.Plain, 0, true) => 2,
            // …t…
            (TimeShape.Plain, 1, true) => 3,
            // …tⁿ…
            (TimeShape.Plain, _, true) => 4,
            // …e^(at)…
            (TimeShape.Plain, 0, false) => 5,
            // …tⁿe^(at)…
            (TimeShape.Plain, _, false) => 6,
            // …sin…
            (TimeShape.Sine, 0, true) => 7,
            // …cos…
            (TimeShape.Cosine, 0, true) => 8,
            // …e·sin…
            (TimeShape.Sine, 0, false) => 9,
            // …e·cos…
            (TimeShape.Cosine, 0, false) => 10,
            // …t·sin…
            (TimeShape.Sine, _, _) => 13,
            // …t·cos.
            _ => 14,
        };
    }
}
