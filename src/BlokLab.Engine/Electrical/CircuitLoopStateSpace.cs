// Biblioteki: kultura liczb, algebra, wzory, rozwiązania i równania stanu.
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.StateSpace;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The state equations of a single loop as in task 5 of the classes (ELE-024): x₁ = u_C, x₂ = i_L (the current of the loop),
/// ẋ₁ = du_C/dt = i/C = (1/C)·x₂, Kirchhoff's voltage law e(t) = u_C + L·di/dt + R·i gives ẋ₂ = −(1/L)x₁ − (R/L)x₂ + e(t)/L,
/// then „równanie stanu” and „równanie wyjścia” with their matrices. A loop without an inductor takes the current from the law:
/// i = (e − Σu_C)/ΣR. A and B are computed here on their own and must equal the general model; otherwise null.
/// </summary>
// Równania stanu jednego oczka tokiem z zajęć.
internal static class CircuitLoopStateSpace
{
    // Czas t jako wzór.
    private static MathNode T { get; } = new MathNode.Symbol("t");

    // Prąd oczka i.
    private static MathNode I { get; } = new MathNode.Symbol("i");

    /// <summary>The solution for a single loop with at most one inductor, or null for other circuits.</summary>
    // Rozwiązanie dla jednego oczka albo null.
    internal static Solution? Explain(Circuit circuit, CircuitStateSpace space)
    {
        // Oczko z elementami zgodnymi z obiegiem.
        if (CircuitEquation.LoopOf(circuit) is not { } loop || loop.Any(item => item.Sign < 0))
        {
            // Inny obwód.
            return null;
        }

        // Elementy oczka po kolei.
        PassivePart[] parts = [.. loop.Select(item => item.Part)];
        // Kondensatory.
        CapacitorPart[] capacitors = [.. parts.OfType<CapacitorPart>()];
        // Cewki.
        InductorPart[] inductors = [.. parts.OfType<InductorPart>()];
        // Suma rezystancji.
        RationalFunction resistance = parts.OfType<ResistorPart>().Aggregate(RationalFunction.Zero, (sum, part) => sum + part.Value);
        // Najwyżej jedna cewka; bez cewki prąd z rezystorów.
        if (inductors.Length > 1 || (inductors.Length == 0 && resistance.IsZero))
        {
            // Inny tok.
            return null;
        }

        // Zmienne stanu w kolejności modelu: kondensatory, potem cewka.
        PassivePart[] states = [.. capacitors, .. inductors];
        // Ta sama kolejność co w modelu ogólnym.
        if (!states.Select(part => part.Name).SequenceEqual(space.States.Select(part => part.Name), StringComparer.Ordinal))
        {
            // Inny tok.
            return null;
        }

        // Liczba zmiennych stanu.
        int n = states.Length;
        // Macierze A i B liczone z oczka.
        (RationalFunction[,] a, RationalFunction[] b) = Matrices(capacitors, inductors, resistance, n);
        // Model ogólny.
        StateSpaceModel model = space.Model;
        // Muszą być równe modelowi ogólnemu.
        for (int row = 0; row < n; row++)
        {
            // Wyraz wejścia.
            if (b[row] != model.B[row, 0] || Enumerable.Range(0, n).Any(column => a[row, column] != model.A[row, column]))
            {
                // Inny tok.
                return null;
            }
        }

        // Wymuszenie e(t).
        MathNode e = new MathNode.Function(CircuitLoopTransfer.FunctionName(circuit.InputSource!.Name), T);
        // Zmienne stanu x₁, x₂, …
        MathNode[] x = [.. Enumerable.Range(1, n).Select(index => (MathNode)new MathNode.Symbol("x", index.ToString(CultureInfo.InvariantCulture)))];
        // Pochodne ẋ₁, ẋ₂, …
        MathNode[] dx = [.. Enumerable.Range(1, n).Select(index => (MathNode)new MathNode.Symbol("ẋ", index.ToString(CultureInfo.InvariantCulture)))];
        // Kroki.
        List<SolutionStep> steps = [];
        // Krok 1: zmienne stanu.
        MathNode[] variables = [.. states.Select((part, index) => MathNode.EquationOf(x[index], Symbol(CircuitStateSpace.StateName(part))))];
        // Opis.
        string current = inductors.Length == 1 ? $" Przez wszystkie elementy oczka płynie ten sam prąd i, więc i_{inductors[0].Name} = i." : string.Empty;
        // Krok.
        steps.Add(new SolutionStep(1, "Zmienne stanu", "circuit.state.loop.variables",
            new RichTextBuilder().AddText((inductors.Length == 1 ? "Zmienne stanu to napięcia kondensatorów i prąd cewki." : "Zmienne stanu to napięcia kondensatorów.") + current).Build(),
            variables, new CircuitSnapshot(circuit, Operator: false, string.Join(",", states.Select(part => part.Name)))));
        // Krok 2: prawo napięciowe z równaniami elementów.
        MathNode law = MathNode.EquationOf(e, MathNode.SumOf(parts.Select(part => new MathNode.SumTerm(false, PartLaw(part)))));
        // Krok.
        steps.Add(new SolutionStep(2, "Prawo napięciowe Kirchhoffa", "circuit.state.loop.kvl",
            new RichTextBuilder().AddText("Obchodzimy oczko zgodnie z prądem: napięcie źródła jest sumą napięć elementów, u_R = R·i, u_L = L·di/dt.").Build(), [law]));
        // Krok 3: pochodne zmiennych stanu.
        List<MathNode> equations = [];
        // Każdy kondensator: ẋ = du_C/dt = i/C = …
        foreach ((CapacitorPart capacitor, int row) in capacitors.Select((part, index) => (part, index)))
        {
            // du_C/dt.
            MathNode derivative = new MathNode.Derivative(Symbol(CircuitStateSpace.StateName(capacitor)), 1, DerivativeNotation.Leibniz);
            // Równanie.
            equations.Add(MathNode.EquationOf(dx[row], derivative, new MathNode.Fraction(I, Name(capacitor)), Combination(a, b, row, x, e)));
        }

        // Cewka: ẋ = di/dt = …
        if (inductors.Length == 1)
        {
            // Równanie.
            equations.Add(MathNode.EquationOf(dx[n - 1], new MathNode.Derivative(I, 1, DerivativeNotation.Leibniz), Combination(a, b, n - 1, x, e)));
        }

        // Opis.
        string rates = inductors.Length == 1
            ? "Pochodna napięcia kondensatora wynika z i = C·du_C/dt, a i = " + UnicodeFormatter.Format(x[n - 1]) + ". Pochodną prądu cewki wyznaczamy z prawa napięciowego: di/dt zostawiamy po lewej stronie i dzielimy przez L."
            : "Pochodna napięcia kondensatora wynika z i = C·du_C/dt, a prąd i wyznaczamy z prawa napięciowego.";
        // Bez cewki: prąd z prawa napięciowego.
        if (inductors.Length == 0)
        {
            // i = (e − Σx)/ΣR.
            equations.Insert(0, MathNode.EquationOf(I, new MathNode.Fraction(MathNode.SumOf([MathNode.Plus(e), .. x.Select(name => new MathNode.SumTerm(true, name))]), CircuitTransfer.Display(resistance))));
        }

        // Krok.
        steps.Add(new SolutionStep(3, "Pochodne zmiennych stanu", "circuit.state.loop.rates", new RichTextBuilder().AddText(rates).Build(), equations));
        // Krok 4: równanie stanu.
        MathNode state = MathNode.EquationOf(Column(dx), MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Matrix(model.A), Column(x))), MathNode.Plus(MathNode.ProductOf(Matrix(model.B), e))));
        // Krok.
        steps.Add(new SolutionStep(4, "Równanie stanu", "circuit.state.loop.state",
            new RichTextBuilder().AddText("Równanie stanu w postaci macierzowej: ẋ = A·x + B·u, gdzie u = e(t).").Build(),
            [state, MathNode.EquationOf(new MathNode.Text("A"), Matrix(model.A)), MathNode.EquationOf(new MathNode.Text("B"), Matrix(model.B))]));
        // Krok 5: równanie wyjścia.
        MathNode output = MathNode.EquationOf(new MathNode.Symbol("y"), MathNode.SumOf(MathNode.Plus(MathNode.ProductOf(Matrix(model.C), Column(x))), MathNode.Plus(MathNode.ProductOf(Matrix(model.D), new MathNode.Symbol("u")))));
        // Krok.
        steps.Add(new SolutionStep(5, "Równanie wyjścia", "circuit.state.loop.output",
            new RichTextBuilder().AddText($"Wyjście {TextFormatter.Format(Symbol(CircuitEquation.UnknownOf(circuit.Output!)))} wyrażamy przez zmienne stanu i wejście: y = C·x + D·u.").Build(),
            [output, MathNode.EquationOf(new MathNode.Text("C"), Matrix(model.C)), MathNode.EquationOf(new MathNode.Text("D"), Matrix(model.D))]));
        // Transmitancja z modelu.
        RationalFunction fromModel = model.Transfer()[0, 0];
        // Zgodna z obwodem.
        bool same = CircuitTransfer.Compute(circuit) == fromModel;
        // Krok 6: sprawdzenie.
        steps.Add(new SolutionStep(6, "Sprawdzenie: transmitancja z równań stanu", "circuit.state.check",
            new RichTextBuilder().AddText("Liczymy G(s) = C(sI − A)⁻¹B + D i porównujemy z transmitancją obwodu.").Build(),
            [MathNode.EquationOf(new MathNode.Text("C(sI − A)⁻¹B + D"), CircuitTransfer.Display(fromModel))],
            kind: StepKind.Check, verdict: same ? "Transmitancja z równań stanu jest równa transmitancji obwodu." : "Transmitancje się różnią: to błąd programu, zgłoś go razem z obwodem."));
        // Wynik: macierze.
        MathNode result = MathNode.RowOf(MathNode.EquationOf(new MathNode.Text("A"), Matrix(model.A)), MathNode.EquationOf(new MathNode.Text("B"), Matrix(model.B)),
            MathNode.EquationOf(new MathNode.Text("C"), Matrix(model.C)), MathNode.EquationOf(new MathNode.Text("D"), Matrix(model.D)));
        // Rozwiązanie.
        return new Solution("Równania stanu i równanie wyjścia obwodu", "Prawo napięciowe Kirchhoffa i równania elementów", steps, result,
            same ? [] : ["Równania stanu nie zgadzają się z transmitancją. To błąd programu: zgłoś go razem z obwodem."], same ? ["transmitancja obwodu: C(sI − A)⁻¹B + D"] : []);
    }

    // Macierze A i B z oczka: ẋ_C = i/C, L·di/dt = e − Σu_C − ΣR·i; bez cewki i = (e − Σu_C)/ΣR.
    private static (RationalFunction[,] A, RationalFunction[] B) Matrices(CapacitorPart[] capacitors, InductorPart[] inductors, RationalFunction resistance, int n)
    {
        // A wypełniona zerami.
        RationalFunction[,] a = new RationalFunction[n, n];
        // B wypełniona zerami.
        RationalFunction[] b = new RationalFunction[n];
        // Zera.
        for (int row = 0; row < n; row++)
        {
            // Wejście.
            b[row] = RationalFunction.Zero;
            // Każda kolumna.
            for (int column = 0; column < n; column++)
            {
                // Zero.
                a[row, column] = RationalFunction.Zero;
            }
        }

        // Z cewką: prąd to ostatnia zmienna stanu.
        if (inductors is [var inductor])
        {
            // Każdy kondensator: ẋ = (1/C)·i.
            for (int row = 0; row < capacitors.Length; row++)
            {
                // 1/C.
                a[row, n - 1] = capacitors[row].Value.Inverse();
                // Prawo napięciowe: −u_C/L.
                a[n - 1, row] = -inductor.Value.Inverse();
            }

            // −ΣR/L.
            a[n - 1, n - 1] = -resistance / inductor.Value;
            // e/L.
            b[n - 1] = inductor.Value.Inverse();
        }
        // Bez cewki: i = (e − Σu_C)/ΣR.
        else
        {
            // Każdy kondensator.
            for (int row = 0; row < n; row++)
            {
                // 1/(ΣR·C).
                RationalFunction rate = (resistance * capacitors[row].Value).Inverse();
                // Wejście.
                b[row] = rate;
                // Każdy kondensator odejmuje swoje napięcie.
                for (int column = 0; column < n; column++)
                {
                    // −1/(ΣR·C).
                    a[row, column] = -rate;
                }
            }
        }

        // Macierze.
        return (a, b);
    }

    // Napięcie elementu w prawie napięciowym: u_C, L·di/dt, R·i.
    private static MathNode PartLaw(PassivePart part) => part switch
    {
        // Rezystor.
        ResistorPart => MathNode.ProductOf(Name(part), I),
        // Cewka.
        InductorPart => MathNode.ProductOf(Name(part), new MathNode.Derivative(I, 1, DerivativeNotation.Leibniz)),
        // Kondensator.
        _ => Symbol(CircuitStateSpace.StateName(part)),
    };

    // Kombinacja Σ aₖ·xₖ + b·e dla wiersza.
    private static MathNode Combination(RationalFunction[,] a, RationalFunction[] b, int row, MathNode[] x, MathNode e)
    {
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każdy wyraz.
        foreach ((RationalFunction value, MathNode name) in Enumerable.Range(0, x.Length).Select(column => (a[row, column], x[column])).Append((b[row], e)))
        {
            // Zero pomijamy.
            if (value.IsZero)
            {
                // Dalej.
                continue;
            }

            // Ujemny.
            bool negative = value.Numerator.Terms.All(term => term.Coefficient.Sign < 0);
            // Wartość bezwzględna.
            RationalFunction magnitude = negative ? -value : value;
            // Wymuszenie jak w zeszycie: e(t)/L; zmienne stanu: (1/C)·x₂.
            MathNode node = ReferenceEquals(name, e) ? CircuitLoopTransfer.Over(magnitude, name) : CircuitLoopTransfer.Times(magnitude, name);
            // Wyraz.
            terms.Add(new MathNode.SumTerm(negative, node));
        }

        // Pusta: 0; jeden dodatni wyraz sam.
        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero) : terms is [{ Negative: false } single] ? single.Node : MathNode.SumOf(terms);
    }

    // Kolumna wzorów.
    private static MathNode Column(MathNode[] items) => new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));

    // Macierz wzorów.
    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(row => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(column => CircuitTransfer.Display(matrix[row, column]))))));

    // Symbol z napisu „u_C”.
    private static MathNode Symbol(string text) => text.Split('_', 2) is [string letter, string index] ? new MathNode.Symbol(letter, index) : new MathNode.Symbol(text);

    // Nazwa elementu jako symbol wartości.
    private static MathNode Name(PassivePart part) => Algebra.Symbol.TryCreate(part.Name, out Algebra.Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(part.Name);
}
