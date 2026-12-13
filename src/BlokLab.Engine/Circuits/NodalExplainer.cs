using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Circuits;

/// <summary>
/// Explains the transfer function of a voltage divider by the method of node potentials: Kirchhoff's current law at every node whose
/// voltage is unknown gives <c>Y·V = b·U_we</c>, solved exactly by Cramer's rule. The result is checked against the impedance method.
/// </summary>
public static class NodalExplainer
{
    /// <summary>The largest number of unknown nodes the solution accepts.</summary>
    public const int MaxUnknowns = 6;

    /// <summary>The solution of <c>U_wy/U_we</c>.</summary>
    /// <exception cref="ArgumentException">The circuit has too many nodes or its node matrix is singular. The message is in Polish.</exception>
    public static Solution Explain(DividerCircuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        CircuitNetlist netlist = CircuitNetlist.From(circuit);
        int[] unknowns = [.. netlist.Unknowns];
        int n = unknowns.Length;
        if (n > MaxUnknowns)
        {
            throw new ArgumentException($"Obwód ma {n} węzłów o nieznanym napięciu, a rozwiązanie krok po kroku obsługuje najwyżej {MaxUnknowns}. Uprość połączenia.");
        }

        int Index(int node) => Array.IndexOf(unknowns, node);
        RationalFunction[,] y = new RationalFunction[n, n];
        RationalFunction[] b = new RationalFunction[n];
        for (int i = 0; i < n; i++)
        {
            b[i] = RationalFunction.Zero;
            for (int j = 0; j < n; j++)
            {
                y[i, j] = RationalFunction.Zero;
            }
        }

        foreach (CircuitBranch branch in netlist.Branches)
        {
            int a = Index(branch.NodeA);
            int c = Index(branch.NodeB);
            if (a >= 0)
            {
                y[a, a] += branch.Admittance;
            }

            if (c >= 0)
            {
                y[c, c] += branch.Admittance;
            }

            if (a >= 0 && c >= 0)
            {
                y[a, c] -= branch.Admittance;
                y[c, a] -= branch.Admittance;
            }
            else if (a >= 0 && branch.NodeB == CircuitNetlist.Input)
            {
                b[a] += branch.Admittance;
            }
            else if (c >= 0 && branch.NodeA == CircuitNetlist.Input)
            {
                b[c] += branch.Admittance;
            }
        }

        RationalMatrix matrix = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => y[r, c])));
        RationalMatrix rhs = new(Enumerable.Range(0, n).Select(r => new[] { b[r] }));
        RationalFunction determinant = matrix.Determinant();
        if (determinant.IsZero)
        {
            throw new ArgumentException("Macierz admitancji węzłów jest osobliwa, więc napięć nie da się wyznaczyć. Sprawdź, czy każdy węzeł ma połączenie ze źródłem lub masą.");
        }

        List<SolutionStep> steps = [];
        steps.Add(new SolutionStep(steps.Count + 1, "Węzły i admitancje", "rlc.nodal.nodes",
            new RichTextBuilder().AddText("Numerujemy węzły: 0 to masa, 1 wejście (napięcie U_we), 2 wyjście (U_wy); każdy węzeł wewnątrz połączenia szeregowego dostaje kolejny numer. Admitancja elementu to Y = 1/Z.").Build(),
            [.. netlist.Branches.Select(branch => MathNode.EquationOf(new MathNode.Text($"Y({branch.Name}) [węzły {branch.NodeA}–{branch.NodeB}]"), DisplayBuilder.FromRational(branch.Admittance)))]));

        List<MathNode> kcl = [];
        foreach (int node in unknowns)
        {
            string terms = string.Join(" + ", netlist.Branches.Where(branch => branch.NodeA == node || branch.NodeB == node)
                .Select(branch => $"Y({branch.Name})·(U{Sub(node)} − U{Sub(branch.NodeA == node ? branch.NodeB : branch.NodeA)})"));
            kcl.Add(new MathNode.Text($"węzeł {node}: {terms} = 0"));
        }

        steps.Add(new SolutionStep(steps.Count + 1, "Prawo prądowe Kirchhoffa w węzłach", "rlc.nodal.kcl",
            new RichTextBuilder().AddText("Suma prądów wypływających z węzła o nieznanym napięciu jest równa zero. Masa ma napięcie 0, a wejście U₁ = U_we.").Build(),
            kcl));

        MathNode voltages = Column(unknowns.Select(node => (MathNode)new MathNode.Symbol("U", node.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        steps.Add(new SolutionStep(steps.Count + 1, "Układ równań Y·U = b·U_we", "rlc.nodal.matrix",
            new RichTextBuilder().AddText("Zbieramy współczynniki: na przekątnej suma admitancji przy węźle, poza nią minus admitancja między węzłami, a po prawej admitancje łączące węzeł z wejściem.").Build(),
            [MathNode.EquationOf(Matrix(matrix), voltages, MathNode.ProductOf(Matrix(rhs), new MathNode.Symbol("U", "we")))]));

        int k = Index(CircuitNetlist.Output);
        RationalMatrix replaced = new(Enumerable.Range(0, n).Select(r => Enumerable.Range(0, n).Select(c => c == k ? b[r] : y[r, c])));
        RationalFunction numerator = replaced.Determinant();
        RationalFunction transfer = numerator / determinant;
        MathNode ratio = new MathNode.Fraction(new MathNode.Symbol("U", "wy"), new MathNode.Symbol("U", "we"));
        steps.Add(new SolutionStep(steps.Count + 1, "Wzór Cramera", "rlc.nodal.cramer",
            new RichTextBuilder().AddText("Napięcie wyjściowe to iloraz dwóch wyznaczników: w liczniku macierz Y z kolumną wyjścia zastąpioną prawą stroną, w mianowniku sama macierz Y.").Build(),
            [
                MathNode.EquationOf(new MathNode.Text("det Y"), DisplayBuilder.FromRational(determinant)),
                MathNode.EquationOf(new MathNode.Text("det Yᵤ"), DisplayBuilder.FromRational(numerator)),
                MathNode.EquationOf(ratio, new MathNode.Fraction(new MathNode.Text("det Yᵤ"), new MathNode.Text("det Y")), DisplayBuilder.FromRational(transfer)),
            ]));

        MathNode result = MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer));
        List<string> verified = [];
        List<string> warnings = [];
        RationalFunction byImpedance = circuit.Shunt.Impedance / (circuit.Series.Impedance + circuit.Shunt.Impedance);
        if (byImpedance == transfer)
        {
            verified.Add("metoda impedancji: Z₂/(Z₁ + Z₂)");
        }
        else
        {
            warnings.Add("Wynik metody potencjałów węzłowych różni się od metody impedancji. To błąd programu: zgłoś go razem z obwodem.");
        }

        return new Solution($"Potencjały węzłowe: {circuit.Series.Describe()} oraz {circuit.Shunt.Describe()}", "Metoda potencjałów węzłowych", steps, result, warnings, verified);
    }

    private static string Sub(int number) => string.Concat(number.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));

    private static MathNode Column(IEnumerable<MathNode> items) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));

    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(r => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(c => DisplayBuilder.FromRational(matrix[r, c]))))));
}
