// Biblioteki: funkcje wymierne, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>
/// Explains the transfer function of a voltage divider by the method of node potentials: Kirchhoff's current law at every node whose
/// voltage is unknown gives <c>Y·V = b·U_we</c>, solved exactly by Cramer's rule. The result is checked against the impedance method.
/// </summary>
// Druga metoda dla obwodu: potencjały węzłowe i wzór Cramera.
public static class NodalExplainer
{
    /// <summary>The largest number of unknown nodes the solution accepts.</summary>
    // Największa liczba nieznanych napięć.
    public const int MaxUnknowns = 6;

    /// <summary>The solution of <c>U_wy/U_we</c>.</summary>
    /// <exception cref="ArgumentException">The circuit has too many nodes or its node matrix is singular. The message is in Polish.</exception>
    // Rozwiązanie metodą węzłową.
    public static Solution Explain(DividerCircuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Gałęzie i węzły.
        CircuitNetlist netlist = CircuitNetlist.From(circuit);
        // Węzły o nieznanym napięciu.
        int[] unknowns = [.. netlist.Unknowns];
        // Ich liczba.
        int n = unknowns.Length;
        // Za dużo węzłów.
        if (n > MaxUnknowns)
        {
            // Komunikat.
            throw new ArgumentException($"Obwód ma {n} węzłów o nieznanym napięciu, a rozwiązanie krok po kroku obsługuje najwyżej {MaxUnknowns}. Uprość połączenia.");
        }

        // Indeks węzła w układzie równań.
        int Index(int node) => Array.IndexOf(unknowns, node);
        // Macierz admitancji.
        RationalFunction[,] y = new RationalFunction[n, n];
        // Prawa strona.
        RationalFunction[] b = new RationalFunction[n];
        // Zerujemy.
        for (int i = 0; i < n; i++)
        {
            // Prawa strona zero.
            b[i] = RationalFunction.Zero;
            // Każda kolumna.
            for (int j = 0; j < n; j++)
            {
                // Zero.
                y[i, j] = RationalFunction.Zero;
            }
        }

        // Każda gałąź.
        foreach (CircuitBranch branch in netlist.Branches)
        {
            // Indeks pierwszego węzła.
            int a = Index(branch.NodeA);
            // Indeks drugiego węzła.
            int c = Index(branch.NodeB);
            // Pierwszy węzeł nieznany.
            if (a >= 0)
            {
                // Admitancja na przekątnej.
                y[a, a] += branch.Admittance;
            }

            // Drugi węzeł nieznany.
            if (c >= 0)
            {
                // Admitancja na przekątnej.
                y[c, c] += branch.Admittance;
            }

            // Oba nieznane.
            if (a >= 0 && c >= 0)
            {
                // Minus admitancja poza przekątną.
                y[a, c] -= branch.Admittance;
                // Symetrycznie.
                y[c, a] -= branch.Admittance;
            }
            // Drugi koniec przy wejściu.
            else if (a >= 0 && branch.NodeB == CircuitNetlist.Input)
            {
                // Do prawej strony.
                b[a] += branch.Admittance;
            }
            // Pierwszy koniec przy wejściu.
            else if (c >= 0 && branch.NodeA == CircuitNetlist.Input)
            {
                // Do prawej strony.
                b[c] += branch.Admittance;
            }
        }

        // Macierz.
        RationalMatrix matrix = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => y[r, c])));
        // Prawa strona jako kolumna.
        RationalMatrix rhs = new(Enumerable.Range(0, n).Select(r => new[] { b[r] }));
        // Wyznacznik.
        RationalFunction determinant = matrix.Determinant();
        // Osobliwa macierz.
        if (determinant.IsZero)
        {
            // Komunikat.
            throw new ArgumentException("Macierz admitancji węzłów jest osobliwa, więc napięć nie da się wyznaczyć. Sprawdź, czy każdy węzeł ma połączenie ze źródłem lub masą.");
        }

        // Kroki.
        List<SolutionStep> steps = [];
        // Krok: węzły i admitancje.
        steps.Add(new SolutionStep(steps.Count + 1, "Węzły i admitancje", "rlc.nodal.nodes",
            new RichTextBuilder().AddText("Numerujemy węzły: 0 to masa, 1 wejście (napięcie U_we), 2 wyjście (U_wy); każdy węzeł wewnątrz połączenia szeregowego dostaje kolejny numer. Admitancja elementu to Y = 1/Z.").Build(),
            [.. netlist.Branches.Select(branch => MathNode.EquationOf(new MathNode.Text($"Y({branch.Name}) [węzły {branch.NodeA}–{branch.NodeB}]"), DisplayBuilder.FromRational(branch.Admittance)))]));

        // Równania Kirchhoffa.
        List<MathNode> kcl = [];
        // Każdy węzeł nieznany.
        foreach (int node in unknowns)
        {
            // Prądy z węzła.
            string terms = string.Join(" + ", netlist.Branches.Where(branch => branch.NodeA == node || branch.NodeB == node)
                .Select(branch => $"Y({branch.Name})·(U{Sub(node)} − U{Sub(branch.NodeA == node ? branch.NodeB : branch.NodeA)})"));
            // Równanie węzła.
            kcl.Add(new MathNode.Text($"węzeł {node}: {terms} = 0"));
        }

        // Krok: prawo prądowe.
        steps.Add(new SolutionStep(steps.Count + 1, "Prawo prądowe Kirchhoffa w węzłach", "rlc.nodal.kcl",
            new RichTextBuilder().AddText("Suma prądów wypływających z węzła o nieznanym napięciu jest równa zero. Masa ma napięcie 0, a wejście U₁ = U_we.").Build(),
            kcl));

        // Kolumna napięć.
        MathNode voltages = Column(unknowns.Select(node => (MathNode)new MathNode.Symbol("U", node.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        // Krok: układ macierzowy.
        steps.Add(new SolutionStep(steps.Count + 1, "Układ równań Y·U = b·U_we", "rlc.nodal.matrix",
            new RichTextBuilder().AddText("Zbieramy współczynniki: na przekątnej suma admitancji przy węźle, poza nią minus admitancja między węzłami, a po prawej admitancje łączące węzeł z wejściem.").Build(),
            [MathNode.EquationOf(Matrix(matrix), voltages, MathNode.ProductOf(Matrix(rhs), new MathNode.Symbol("U", "we")))]));

        // Indeks wyjścia.
        int k = Index(CircuitNetlist.Output);
        // Macierz z kolumną wyjścia zastąpioną prawą stroną.
        RationalMatrix replaced = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => c == k ? b[r] : y[r, c])));
        // Wyznacznik licznika.
        RationalFunction numerator = replaced.Determinant();
        // Transmitancja.
        RationalFunction transfer = numerator / determinant;
        // U_wy/U_we.
        MathNode ratio = new MathNode.Fraction(new MathNode.Symbol("U", "wy"), new MathNode.Symbol("U", "we"));
        // Krok: wzór Cramera.
        steps.Add(new SolutionStep(steps.Count + 1, "Wzór Cramera", "rlc.nodal.cramer",
            new RichTextBuilder().AddText("Napięcie wyjściowe to iloraz dwóch wyznaczników: w liczniku macierz Y z kolumną wyjścia zastąpioną prawą stroną, w mianowniku sama macierz Y.").Build(),
            [
                MathNode.EquationOf(new MathNode.Text("det Y"), DisplayBuilder.FromRational(determinant)),
                MathNode.EquationOf(new MathNode.Text("det Yᵤ"), DisplayBuilder.FromRational(numerator)),
                MathNode.EquationOf(ratio, new MathNode.Fraction(new MathNode.Text("det Yᵤ"), new MathNode.Text("det Y")), DisplayBuilder.FromRational(transfer)),
            ]));

        // Wynik.
        MathNode result = MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer));
        // Metody sprawdzenia.
        List<string> verified = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Sprawdzenie dzielnikiem impedancji.
        RationalFunction byImpedance = circuit.Shunt.Impedance / (circuit.Series.Impedance + circuit.Shunt.Impedance);
        // Zgodne.
        if (byImpedance == transfer)
        {
            // Zapisujemy metodę.
            verified.Add("metoda impedancji: Z₂/(Z₁ + Z₂)");
        }
        // Niezgodne.
        else
        {
            // Ostrzeżenie o błędzie programu.
            warnings.Add("Wynik metody potencjałów węzłowych różni się od metody impedancji. To błąd programu: zgłoś go razem z obwodem.");
        }

        // Rozwiązanie.
        return new Solution($"Potencjały węzłowe: {circuit.Series.Describe()} oraz {circuit.Shunt.Describe()}", "Metoda potencjałów węzłowych", steps, result, warnings, verified);
    }

    // Liczba jako indeks dolny.
    private static string Sub(int number) => string.Concat(number.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));

    // Kolumna jako macierz.
    private static MathNode Column(IEnumerable<MathNode> items) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));

    // Macierz funkcji jako wzór.
    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c]))))));
}
