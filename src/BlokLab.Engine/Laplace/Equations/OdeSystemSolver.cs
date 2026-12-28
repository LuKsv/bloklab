// Kolekcje niezmienne i atrybuty; potem algebra, wzory, odwrotna transformata i rozwiązania.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Solves a system of linear differential equations by the Laplace transform (LRR-015): every equation transformed term by
/// term (W5) with its initial values, the algebraic system in s written as a matrix A(s)·X(s) = b(s), Cramer's rule with
/// the determinants expanded along the first row, the inverse transform of every unknown, and every equation checked by
/// substituting the transforms back.
/// </summary>
// Układ równań różniczkowych metodą operatorową i wzorami Cramera.
public static class OdeSystemSolver
{
    // Znak transformaty.
    private const string LaplaceSign = "ℒ";

    /// <summary>The steps and the result; false with a Polish message when the system is singular or an inverse fails.</summary>
    // Rozwiązuje układ; przy niepowodzeniu podaje powód po polsku.
    public static bool TrySolve(OdeSystem system, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? error) =>
        // Bez oryginałów do wykresu.
        TrySolve(system, out solution, out _, out error);

    /// <summary>Like the other overload, with the original of every unknown for the plot (empty when one cannot be given as a function of time).</summary>
    // Rozwiązuje układ i podaje oryginały niewiadomych (do wykresu).
    public static bool TrySolve(OdeSystem system, [NotNullWhen(true)] out Solution? solution, out ImmutableArray<(string Unknown, TimeExpr Original)> originals, [NotNullWhen(false)] out string? error)
    {
        // Na razie bez oryginałów.
        originals = [];
        // Układ nie może być null.
        ArgumentNullException.ThrowIfNull(system);
        // Na razie brak rozwiązania.
        solution = null;
        // Niewiadome.
        ImmutableArray<string> unknowns = system.Unknowns;
        // Liczba niewiadomych.
        int n = unknowns.Length;
        // Macierz A(s): wielomian przy każdej niewiadomej w każdym równaniu.
        RationalFunction[][] a = [.. system.Equations.Select(e => unknowns.Select(u => Polynomial(e, u).ToRational()).ToArray())];
        // Prawe strony b(s): transformata wymuszenia i warunki początkowe.
        RationalFunction[] b = [.. system.Equations.Select(e => Right(system, e))];
        // Macierz.
        var matrix = new RationalMatrix(a);
        // Wyznacznik główny.
        RationalFunction w = matrix.Determinant();
        // Układ osobliwy…
        if (w.IsZero)
        {
            // …błąd.
            error = "Wyznacznik układu W(s) jest równy zero: równania są zależne i układ nie wyznacza niewiadomych. Sprawdź, czy każde równanie wnosi coś nowego.";
            // Porażka.
            return false;
        }

        // Wyznaczniki z kolumną zastąpioną prawą stroną.
        RationalMatrix[] replaced = [.. Enumerable.Range(0, n).Select(i => Replace(a, b, i))];
        // Transformaty niewiadomych.
        RationalFunction[] x = [.. replaced.Select(m => m.Determinant() / w)];
        // Kroki.
        List<SolutionStep> steps = [GivenStep(system)];
        // Każde równanie rozpisane po kolei.
        for (int i = 0; i < system.Equations.Length; i++)
        {
            // Krok równania.
            steps.Add(EquationStep(steps.Count + 1, system, i, a[i], b[i]));
        }

        // Zapis macierzowy.
        steps.Add(MatrixStep(steps.Count + 1, unknowns, matrix, b));
        // Wzory Cramera.
        steps.Add(CramerStep(steps.Count + 1, unknowns, matrix, replaced, w, x));
        // Wyniki w czasie.
        List<MathNode> results = [];
        // Sprawdzenia transformat odwrotnych.
        bool inverted = true;
        // Dla każdej niewiadomej…
        for (int i = 0; i < n; i++)
        {
            // …zadanie „znajdź oryginał”…
            var task = new SFunctionTask(TransformName(unknowns[i]), x[i], BigRational.Zero);
            // …nie wyszło…
            if (!OriginalExplainer.TryExplain(task, out Solution? inverse, out string? message))
            {
                // …powód.
                error = $"Nie udało się znaleźć oryginału {unknowns[i]}(t): {message}";
                // Porażka.
                return false;
            }

            // …jego kroki bez „Dane”, z nazwą niewiadomej w tytule…
            foreach (SolutionStep step in inverse.Steps.Where(s => s.RuleId != "blocks.data"))
            {
                // …przenumerowane.
                steps.Add(new SolutionStep(steps.Count + 1, $"{unknowns[i]}(t): {step.Title}", step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
            }

            // …wynik z nazwą niewiadomej: x(t) = …
            results.Add(MathNode.EquationOf(new MathNode.Evaluated(Symbol(unknowns[i]), new MathNode.Symbol("t")), inverse.Result is MathNode.Equation equation ? equation.Sides[^1] : inverse.Result));
            // …odwrotna sprawdzona.
            inverted &= inverse.VerifiedBy.Length > 0;
        }

        // Oryginały do wykresu (wszystkie albo żaden).
        List<(string Unknown, TimeExpr Original)> times = [];
        // Dla każdej niewiadomej…
        for (int i = 0; i < n; i++)
        {
            // …oryginał metodą residuów…
            if (ResidueInverse.TrySolve(x[i], out _, out _, out TimeExpr? original, out _))
            {
                // …zapisany.
                times.Add((unknowns[i], original));
            }
        }

        // Sprawdzenie każdego równania.
        (SolutionStep check, bool holds) = CheckStep(steps.Count + 1, unknowns, a, b, x);
        // Dodajemy.
        steps.Add(check);
        // Niezgodne…
        if (!holds)
        {
            // …błąd programu.
            error = "Wynik nie spełnia któregoś równania układu: to błąd programu. Zgłoś to zadanie.";
            // Porażka.
            return false;
        }

        // Co się zgadza.
        List<string> verified = ["podstawienie do każdego równania (w dziedzinie s)", .. inverted ? new[] { "transformata odwrotna każdej niewiadomej" } : []];
        // Rozwiązanie.
        solution = new Solution(
            $"Układ {n} równań różniczkowych",
            "Metoda operatorowa: transformata Laplace’a każdego równania, układ w s rozwiązany wzorami Cramera, oryginał każdej niewiadomej.",
            steps,
            MathNode.RowOf(Separated(results)),
            [],
            verified);
        // Oryginały, gdy są wszystkie.
        originals = times.Count == n ? [.. times] : [];
        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Wyniki rozdzielone przecinkami.
    private static IEnumerable<MathNode> Separated(List<MathNode> results)
    {
        // Dla każdego wyniku…
        for (int i = 0; i < results.Count; i++)
        {
            // …przecinek przed kolejnym…
            if (i > 0)
            {
                // …separator.
                yield return new MathNode.Text(",");
            }

            // …wynik.
            yield return results[i];
        }
    }

    // Wielomian w s przy niewiadomej: Σ aₖ sᵏ.
    private static ParamPolynomial Polynomial(OdeSystemEquation equation, string unknown) =>
        equation.Coefficients.TryGetValue(unknown, out ImmutableArray<RationalFunction> values) ? ParamPolynomial.FromAscending(values) : ParamPolynomial.Zero;

    // Wartość warunku x⁽ᵏ⁾(0⁺) (brak: zero).
    private static RationalFunction Condition(OdeSystem system, string unknown, int order) =>
        system.Conditions.TryGetValue(unknown, out ImmutableSortedDictionary<int, RationalFunction>? values) && values.TryGetValue(order, out RationalFunction? value) ? value : RationalFunction.Zero;

    // Wielomian warunków do pochodnej rzędu k: sᵏ⁻¹x(0⁺) + … + x⁽ᵏ⁻¹⁾(0⁺).
    private static ParamPolynomial InitialPart(OdeSystem system, string unknown, int order) =>
        ParamPolynomial.FromAscending(Enumerable.Range(0, order).Select(power => Condition(system, unknown, order - 1 - power)));

    // Prawa strona w s: transformata wymuszenia plus warunki przeniesione na prawo.
    private static RationalFunction Right(OdeSystem system, OdeSystemEquation equation)
    {
        // Transformata wymuszenia.
        RationalFunction right = equation.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // Dla każdej niewiadomej…
        foreach ((string unknown, ImmutableArray<RationalFunction> values) in equation.Coefficients)
        {
            // …dla każdej pochodnej…
            for (int k = 1; k < values.Length; k++)
            {
                // …warunki razy współczynnik.
                right += (InitialPart(system, unknown, k) * values[k]).ToRational();
            }
        }

        // Wynik.
        return right;
    }

    // Macierz z kolumną i zastąpioną prawą stroną.
    private static RationalMatrix Replace(RationalFunction[][] a, RationalFunction[] b, int column) =>
        new(a.Select((row, r) => row.Select((value, c) => c == column ? b[r] : value)));

    // Nazwa transformaty: x → X, i_L → I_L.
    private static string TransformName(string unknown) => char.ToUpperInvariant(unknown[0]) + unknown[1..];

    // Symbol funkcji czasu.
    private static MathNode Symbol(string name) => LinearOde.SymbolOf(name);

    // X(s).
    private static MathNode TransformOf(string unknown) => new MathNode.Evaluated(Symbol(TransformName(unknown)), SDisplay.S);

    // x⁽ᵏ⁾ (bez argumentu).
    private static MathNode DerivativeOf(string unknown, int order) =>
        order == 0 ? Symbol(unknown) : new MathNode.Derivative(Symbol(unknown), order);

    // ℒ{…}.
    private static MathNode L(MathNode argument) => new MathNode.Function(LaplaceSign, argument, FunctionBrackets.Curly);

    /// <summary>The equations of <paramref name="system"/> as they were read, one formula each (the preview of the window).</summary>
    // Równania układu jako wzory.
    public static IReadOnlyList<MathNode> EquationsOf(OdeSystem system)
    {
        // Układ nie może być null.
        ArgumentNullException.ThrowIfNull(system);
        // Wzór każdego równania.
        return [.. system.Equations.Select(equation => EquationNode(system.Unknowns, equation))];
    }

    // Równanie układu tak, jak je wczytano: Σ aₖ x⁽ᵏ⁾ = f(t).
    private static MathNode EquationNode(ImmutableArray<string> unknowns, OdeSystemEquation equation)
    {
        // Składniki lewej strony.
        List<MathNode.SumTerm> left = [];
        // Dla każdej niewiadomej…
        foreach (string unknown in unknowns.Where(equation.Coefficients.ContainsKey))
        {
            // …od najwyższej pochodnej…
            ImmutableArray<RationalFunction> values = equation.Coefficients[unknown];
            // …każdy niezerowy współczynnik.
            for (int k = values.Length - 1; k >= 0; k--)
            {
                // Zero…
                if (!values[k].IsZero)
                {
                    // …pominięte, reszta jako składnik.
                    left.Add(ParamValue.Term(values[k], DerivativeOf(unknown, k)));
                }
            }
        }

        // Równanie.
        return MathNode.EquationOf(MathNode.SumOf(left), TimeDisplay.Sum(equation.Forcing));
    }

    // Krok „Dane”: równania i warunki początkowe.
    private static SolutionStep GivenStep(OdeSystem system)
    {
        // Równania.
        List<MathNode> formulas = [.. system.Equations.Select(e => EquationNode(system.Unknowns, e))];
        // Warunki każdej niewiadomej do jej rzędu.
        foreach (string unknown in system.Unknowns)
        {
            // Dla każdego potrzebnego warunku…
            for (int k = 0; k < system.OrderOf(unknown); k++)
            {
                // …x⁽ᵏ⁾(0⁺) = wartość.
                formulas.Add(MathNode.EquationOf(new MathNode.Evaluated(DerivativeOf(unknown, k), new MathNode.OneSided(new MathNode.Number(BigRational.Zero))), ParamValue.Signed(Condition(system, unknown, k))));
            }
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText($"Układ {system.Equations.Length.ToString(CultureInfo.InvariantCulture)} równań z niewiadomymi {string.Join(", ", system.Unknowns.Select(u => u + "(t)"))}. ")
            .AddText("Warunków niepodanych w zadaniu nie ma, więc przyjmujemy dla nich zero.")
            .Build();
        // Krok.
        return new SolutionStep(1, "Dane", "dane", body, formulas);
    }

    // Krok jednego równania: transformata każdego wyrazu, potem równanie w s.
    private static SolutionStep EquationStep(int number, OdeSystem system, int index, RationalFunction[] row, RationalFunction right)
    {
        // Równanie.
        OdeSystemEquation equation = system.Equations[index];
        // Wzory.
        List<MathNode> formulas = [EquationNode(system.Unknowns, equation)];
        // Dla każdej niewiadomej i pochodnej rzędu ≥ 1…
        foreach (string unknown in system.Unknowns.Where(equation.Coefficients.ContainsKey))
        {
            // …od najwyższej…
            for (int k = equation.Coefficients[unknown].Length - 1; k >= 1; k--)
            {
                // …ℒ{x⁽ᵏ⁾} = sᵏX(s) − sᵏ⁻¹x(0⁺) − … z wartościami.
                formulas.Add(MathNode.EquationOf(
                    L(DerivativeOf(unknown, k)),
                    MathNode.SumOf([MathNode.Plus(MathNode.ProductOf(SDisplay.PowerOfS(k), TransformOf(unknown))), .. SDisplay.PolynomialTerms(InitialPart(system, unknown, k), negate: true)])));
            }
        }

        // Wymuszenie niezerowe…
        if (!equation.Forcing.IsEmpty)
        {
            // …jego transformata.
            formulas.Add(MathNode.EquationOf(L(TimeDisplay.Sum(equation.Forcing)), DisplayBuilder.FromRational(equation.Forcing.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()))));
        }

        // Równanie w s: Σ Pⱼ(s)·Xⱼ(s) = b(s).
        formulas.Add(MathNode.EquationOf(SideInS(system.Unknowns, row), DisplayBuilder.FromRational(right)));
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText($"Równanie {(index + 1).ToString(CultureInfo.InvariantCulture)} przekształcamy wyraz po wyrazie: pochodne wzorem W5 z warunkami w 0⁺, wymuszenie z tablicy. ")
            .AddText("Wyrazy z transformatami niewiadomych zostają po lewej, warunki początkowe przenosimy na prawo.")
            .Build();
        // Krok.
        return new SolutionStep(number, $"Równanie {(index + 1).ToString(CultureInfo.InvariantCulture)} rozpisane po kolei", "W5", body, formulas);
    }

    // Lewa strona w s: Σ Pⱼ(s)·Xⱼ(s).
    private static MathNode SideInS(ImmutableArray<string> unknowns, RationalFunction[] row)
    {
        // Składniki.
        List<MathNode.SumTerm> terms = [];
        // Dla każdej niewiadomej…
        for (int j = 0; j < unknowns.Length; j++)
        {
            // …wielomian…
            ParamPolynomial polynomial = ParamPolynomial.FromPolynomial(row[j].Numerator);
            // …zero: pomijamy…
            if (polynomial.IsZero)
            {
                // …dalej.
                continue;
            }

            // …stała: zwykły współczynnik, inaczej nawias razy X(s).
            terms.Add(polynomial.Degree == 0
                ? ParamValue.Term(polynomial[0], TransformOf(unknowns[j]))
                : MathNode.Plus(MathNode.ProductOf(new MathNode.Group(SDisplay.Polynomial(polynomial)), TransformOf(unknowns[j]))));
        }

        // Suma.
        return MathNode.SumOf(terms);
    }

    // Krok zapisu macierzowego A(s)·X(s) = b(s).
    private static SolutionStep MatrixStep(int number, ImmutableArray<string> unknowns, RationalMatrix matrix, RationalFunction[] b)
    {
        // A(s)·X(s) = b(s).
        MathNode formula = MathNode.EquationOf(
            MathNode.ProductOf(Matrix(matrix), Column(unknowns.Select(TransformOf))),
            Column(b.Select(DisplayBuilder.FromRational)));
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Równania w s tworzą układ liniowy (algebraiczny) względem transformat niewiadomych. ")
            .AddText("W wierszu k macierzy A(s) stoją wielomiany przy kolejnych niewiadomych w równaniu k, a w kolumnie prawej strony: wymuszenia i warunki początkowe.")
            .Build();
        // Krok.
        return new SolutionStep(number, "Układ w s zapisany macierzowo", "uklad.macierz", body, [formula]);
    }

    // Krok wzorów Cramera z wyznacznikami rozwiniętymi względem pierwszego wiersza.
    private static SolutionStep CramerStep(int number, ImmutableArray<string> unknowns, RationalMatrix matrix, RationalMatrix[] replaced, RationalFunction w, RationalFunction[] x)
    {
        // Wzory: W(s).
        List<MathNode> formulas = [Determinant(new MathNode.Text("W(s)"), matrix)];
        // Dla każdej niewiadomej…
        for (int i = 0; i < unknowns.Length; i++)
        {
            // …nazwa wyznacznika Wₓ(s)…
            MathNode name = new MathNode.Text($"W_{unknowns[i]}(s)");
            // …jego rozwinięcie…
            formulas.Add(Determinant(name, replaced[i]));
            // …X(s) = Wₓ/W = wynik.
            formulas.Add(MathNode.EquationOf(TransformOf(unknowns[i]), new MathNode.Fraction(name, new MathNode.Text("W(s)")), DisplayBuilder.FromRational(x[i])));
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Wzory Cramera: każda transformata to iloraz dwóch wyznaczników. W(s) to wyznacznik macierzy układu (niezerowy), ")
            .AddText("a w wyznaczniku dla danej niewiadomej jej kolumnę zastępujemy kolumną prawych stron. Wyznaczniki rozwijamy względem pierwszego wiersza (Laplace), znaki na przemian.")
            .Build();
        // Krok.
        return new SolutionStep(number, "Rozwiązanie wzorami Cramera", "uklad.cramer", body, formulas);
    }

    // det M = Σ (−1)ʲ m₀ⱼ·det M₀ⱼ = wartość, dla 1×1 sam element.
    private static MathNode Determinant(MathNode name, RationalMatrix matrix)
    {
        // Macierz 1×1…
        if (matrix.RowCount == 1)
        {
            // …wyznacznik to element.
            return MathNode.EquationOf(name, DisplayBuilder.FromRational(matrix[0, 0]));
        }

        // Składniki rozwinięcia.
        List<MathNode.SumTerm> expansion = [];
        // Składniki z wartościami minorów.
        List<MathNode.SumTerm> values = [];
        // Dla każdej kolumny pierwszego wiersza…
        for (int j = 0; j < matrix.ColumnCount; j++)
        {
            // …element…
            RationalFunction element = matrix[0, j];
            // …zero: pomijamy…
            if (element.IsZero)
            {
                // …dalej.
                continue;
            }

            // …minor…
            RationalMatrix minor = matrix.Minor(0, j);
            // …znak (−1)ʲ…
            bool negative = j % 2 == 1;
            // …m₀ⱼ·det M₀ⱼ jako wzór…
            expansion.Add(new MathNode.SumTerm(negative, MathNode.ProductOf(new MathNode.Group(DisplayBuilder.FromRational(element)), new MathNode.Function("det", Matrix(minor), FunctionBrackets.Round))));
            // …i z wartością minora.
            values.Add(new MathNode.SumTerm(negative, MathNode.ProductOf(new MathNode.Group(DisplayBuilder.FromRational(element)), new MathNode.Group(DisplayBuilder.FromRational(minor.Determinant())))));
        }

        // Wyznacznik.
        RationalFunction value = matrix.Determinant();
        // W = det[…] = rozwinięcie = z wartościami = wynik (rozwinięcie pominięte dla 2×2, gdzie minory to elementy).
        return matrix.RowCount == 2
            ? MathNode.EquationOf(name, Matrix(matrix), MathNode.SumOf(values), DisplayBuilder.FromRational(value))
            : MathNode.EquationOf(name, Matrix(matrix), MathNode.SumOf(expansion), MathNode.SumOf(values), DisplayBuilder.FromRational(value));
    }

    // Krok sprawdzenia: każde równanie w s po podstawieniu transformat.
    private static (SolutionStep Step, bool Holds) CheckStep(int number, ImmutableArray<string> unknowns, RationalFunction[][] a, RationalFunction[] b, RationalFunction[] x)
    {
        // Wzory.
        List<MathNode> formulas = [];
        // Czy wszystkie się zgadzają.
        bool holds = true;
        // Dla każdego równania…
        for (int i = 0; i < a.Length; i++)
        {
            // …lewa strona po podstawieniu…
            RationalFunction left = Enumerable.Range(0, unknowns.Length).Aggregate(RationalFunction.Zero, (sum, j) => sum + (a[i][j] * x[j]));
            // …zgodne…
            bool same = left == b[i];
            // …zapamiętujemy…
            holds &= same;
            // …lewa = prawa (opis).
            formulas.Add(MathNode.RowOf(
                MathNode.EquationOf(SideInS(unknowns, a[i]), DisplayBuilder.FromRational(left)),
                new MathNode.Text(same ? $"  — zgodne z prawą stroną równania {(i + 1).ToString(CultureInfo.InvariantCulture)}" : $"  — niezgodne z równaniem {(i + 1).ToString(CultureInfo.InvariantCulture)}")));
        }

        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Podstawiamy znalezione transformaty do każdego równania w s i liczymy lewą stronę dokładnie (na ułamkach). ")
            .AddText("Wynik musi być równy prawej stronie: wtedy Cramer nie pomylił się w żadnym wyznaczniku. Każdy oryginał sprawdzono osobno przy jego transformacie odwrotnej.")
            .Build();
        // Krok.
        return (new SolutionStep(number, "Sprawdzenie każdego równania", "uklad.sprawdzenie", body, formulas, kind: StepKind.Check,
            verdict: holds ? "zgodne z każdym równaniem układu" : "niezgodne z równaniami układu: to błąd programu"), holds);
    }

    // Macierz jako wzór.
    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c]))))));

    // Kolumna jako wzór.
    private static MathNode Column(IEnumerable<MathNode> items) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));
}
