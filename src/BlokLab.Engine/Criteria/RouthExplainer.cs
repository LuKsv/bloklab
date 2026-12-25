// Biblioteki: niezmienne tablice, funkcje wymierne, wzory i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>Explains the building of a Routh table: the polynomial, the two first rows, every next row with the formula of its elements, and the table.</summary>
// Tłumaczy tablicę Routha wiersz po wierszu.
public static class RouthExplainer
{
    /// <summary>The solution with one step per row; a table that stopped early says why in a warning.</summary>
    // Rozwiązanie z tablicy.
    public static Solution Explain(RouthTable table)
    {
        // Tablica musi być podana.
        ArgumentNullException.ThrowIfNull(table);
        // Kroki.
        List<SolutionStep> steps = [];
        // Wielomian jako wzór.
        MathNode polynomial = DisplayBuilder.FromPolynomial(table.Polynomial.Polynomial);
        // Krok: wielomian.
        steps.Add(new SolutionStep(1, "Wielomian charakterystyczny", "routh.polynomial",
            new RichTextBuilder().AddText("Układ jest stabilny, gdy wszystkie pierwiastki wielomianu charakterystycznego mają ujemną część rzeczywistą. Badamy go tablicą Routha.").Build(),
            [MathNode.EquationOf(new MathNode.Symbol("W"), polynomial)]));

        // Krok: dwa pierwsze wiersze.
        steps.Add(new SolutionStep(2, "Dwa pierwsze wiersze", "routh.first-rows",
            new RichTextBuilder().AddText("Pierwszy wiersz tworzą współczynniki przy kolejnych parzystych potęgach s (od najwyższej), drugi przy nieparzystych. Brakujące miejsca wypełniamy zerami.").Build(),
            [Matrix(table.Rows.Take(2).ToArray())]));

        // Każdy kolejny wiersz.
        for (int index = 2; index < table.Rows.Length; index++)
        {
            // Wiersz.
            RouthRow row = table.Rows[index];
            // Wiersz wyżej.
            RouthRow above = table.Rows[index - 1];
            // Dwa wiersze wyżej.
            RouthRow twoAbove = table.Rows[index - 2];
            // Wzory kroku.
            List<MathNode> formulas = [];
            // Wzór ogólny elementu.
            MathNode formulaPattern = new MathNode.Fraction(
                MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(new MathNode.Symbol("a"), new MathNode.Symbol("d"))), MathNode.Minus(MathNode.ProductOf(new MathNode.Symbol("b"), new MathNode.Symbol("c")))),
                new MathNode.Symbol("a"));
            // Wiersz z pochodnej wielomianu pomocniczego.
            bool derived = row.Kind == RouthRowKind.AuxiliaryDerivative;
            // Zwykły wiersz.
            if (!derived)
            {
                // Wzór ogólny.
                formulas.Add(MathNode.EquationOf(new MathNode.Symbol("x"), formulaPattern));
            }

            // Każdy element wiersza.
            for (int j = 0; !derived && j + 1 < row.Cells.Length; j++)
            {
                // Same zera pomijamy.
                if (row.Cells[j].IsZero && above.Cells[j + 1].IsZero && twoAbove.Cells[j + 1].IsZero)
                {
                    // Dalej.
                    continue;
                }

                // Wzór z podstawionymi liczbami.
                MathNode substituted = new MathNode.Fraction(
                    MathNode.SumOf(
                        MathNode.Plus(MathNode.ProductOf(Wrap(above.First), Wrap(twoAbove.Cells[j + 1]))),
                        MathNode.Minus(MathNode.ProductOf(Wrap(twoAbove.First), Wrap(above.Cells[j + 1])))),
                    DisplayBuilder.FromRational(above.First));
                // Zero zastąpione przez ε.
                bool replaced = row.Kind == RouthRowKind.EpsilonReplaced && j == 0;
                // Nazwa elementu.
                MathNode cellName = new MathNode.Symbol("r", $"{row.Power},{j + 1}");
                // Równanie elementu.
                formulas.Add(MathNode.EquationOf(cellName, substituted, replaced ? new MathNode.Number(BigRational.Zero) : DisplayBuilder.FromRational(row.Cells[j])));
                // Zastąpiony.
                if (replaced)
                {
                    // Element = ε.
                    formulas.Add(MathNode.EquationOf(cellName, new MathNode.Symbol("ε")));
                }
            }

            // Tablica do tego wiersza.
            formulas.Add(Matrix([.. table.Rows.Take(index + 1)]));
            // Opis kroku.
            RichTextBuilder body = new RichTextBuilder().AddText($"Wiersz przy s^{row.Power}:");
            // Zwykły wiersz.
            if (!derived)
            {
                // Opis wzoru.
                body.AddText(" każdy element to ")
                    .AddMath(formulaPattern, MathDisplayMode.Inline)
                    .AddText(", gdzie a jest pierwszym elementem wiersza wyżej, b pierwszym elementem dwa wiersze wyżej, a c i d to elementy stojące w następnej kolumnie (c w wierszu wyżej, d w wierszu dwa wyżej).");
            }
            // Wiersz z wielomianu pomocniczego.
            if (row.Kind == RouthRowKind.AuxiliaryDerivative && table.Auxiliaries.FirstOrDefault(a => a.RowIndex == index) is { } auxiliary)
            {
                // Wielomian pomocniczy.
                formulas.Insert(0, MathNode.EquationOf(new MathNode.Symbol("A"), DisplayBuilder.FromRational(auxiliary.ToFunction())));
                // Jego pochodna.
                formulas.Insert(1, MathNode.EquationOf(new MathNode.Fraction(new MathNode.Symbol("d", "A"), new MathNode.Symbol("d", "s")), DisplayBuilder.FromRational(auxiliary.ToDerivative())));
                // Opis.
                body.AddText(" Cały ten wiersz wyszedł zerowy. Bierzemy wielomian pomocniczy z wiersza wyżej, liczymy jego pochodną i jej współczynniki wpisujemy w miejsce zer. Pierwiastki wielomianu pomocniczego leżą symetrycznie względem początku układu współrzędnych (pary ±r albo ±jω) i są pierwiastkami wielomianu charakterystycznego.");
            }

            // Wiersz z ε.
            if (row.Kind == RouthRowKind.EpsilonReplaced)
            {
                // Opis metody ε.
                body.AddText(" Pierwszy element wyszedł równy zero, więc zastępujemy go małą liczbą dodatnią ε i liczymy dalej; znaki oceniamy przy ε → 0⁺.");
            }

            // Krok z wierszem.
            steps.Add(new SolutionStep(steps.Count + 1, $"Wiersz s^{row.Power}", "routh.row", body.Build(), formulas));
        }

        // Ostrzeżenia.
        List<string> warnings = [];
        // Zero w pierwszej kolumnie.
        if (table.Problem == RouthProblem.ZeroInFirstColumn)
        {
            // Ostrzeżenie.
            warnings.Add($"Pierwszy element wiersza s^{table.Rows[^1].Power} jest równy zero, więc nie można liczyć dalej wprost (metoda ε).");
        }
        // Wiersz zerowy.
        else if (table.Problem == RouthProblem.ZeroRow)
        {
            // Ostrzeżenie.
            warnings.Add($"Cały wiersz s^{table.Rows[^1].Power} jest zerowy: potrzebny jest wielomian pomocniczy.");
        }

        // Tablica z wyróżnieniem.
        MathNode result = Matrix([.. table.Rows], table);
        // Werdykt.
        RouthVerdict? verdict = RouthCriterion.Judge(table);
        // Krok: gotowa tablica.
        steps.Add(new SolutionStep(steps.Count + 1, "Tablica Routha", "routh.table",
            new RichTextBuilder().AddText(table.IsComplete ? "Gotowa tablica; zmiany znaku w pierwszej kolumnie (zaznaczona) dają liczbę pierwiastków w prawej półpłaszczyźnie." + SignsSentence(table) : "Tablica zbudowana do miejsca, w którym trzeba zastosować przypadek szczególny.").Build(),
            [result]));
        // Werdykt jest.
        if (verdict is not null)
        {
            // Liczby pierwiastków.
            string counts = $"Pierwiastki: w prawej półpłaszczyźnie {verdict.RightHalfPlaneRoots}, na osi urojonej {verdict.ImaginaryAxisRoots}, w lewej {verdict.LeftHalfPlaneRoots}.";
            // Krok: wniosek.
            steps.Add(new SolutionStep(steps.Count + 1, "Wniosek", "routh.verdict", new RichTextBuilder().AddText(verdict.Justification + " " + counts).Build()));
        }

        // Rozwiązanie.
        return new Solution($"Tablica Routha dla {UnicodeFormatter.Format(polynomial)}", "Kryterium Routha", steps, result, warnings);
    }

    // A negative or compound element is put in parentheses so a product stays readable.
    private static MathNode Wrap(RationalFunction value)
    {
        // Wzór elementu.
        MathNode node = DisplayBuilder.FromRational(value);
        // Nawias, gdy złożony.
        return node is MathNode.Number or MathNode.Symbol ? node : new MathNode.Group(node);
    }

    // The table as a matrix: the label of the row (s^k) and the elements.
    // The first column (the one after the label) is emphasised, and so are the rows where its sign changes.
    // Partial tables (the rows built so far) are drawn without emphasis; the finished one passes its table.
    private static MathNode Matrix(RouthRow[] rows, RouthTable? emphasised = null) =>
        new MathNode.Matrix(
            new ValueList<ValueList<MathNode>>(rows.Select(row => new ValueList<MathNode>(
                [new MathNode.Power(new MathNode.Symbol("s"), new MathNode.Number(row.Power)), .. row.Cells.Select(DisplayBuilder.FromRational)]))),
            EmphasisColumn: emphasised is null ? null : 1,
            EmphasisRows: emphasised is null ? null : new ValueList<int>(emphasised.SignChangeRows));

    // "Znaki pierwszej kolumny: + + − +; zmian znaku: 2." when every sign is known.
    private static string SignsSentence(RouthTable table)
    {
        // Znaki pierwszej kolumny.
        ImmutableArray<int?> signs = table.FirstColumnSigns;
        // Nieznany znak.
        if (signs.Any(sign => sign is null))
        {
            // Bez zdania.
            return string.Empty;
        }

        // Znaki jako tekst.
        string text = string.Join(" ", signs.Select(sign => sign!.Value switch { > 0 => "+", < 0 => "−", _ => "0" }));
        // Zdanie.
        return $" Znaki pierwszej kolumny: {text}; zmian znaku: {table.SignChangeRows.Length}.";
    }
}
