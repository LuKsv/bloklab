// Biblioteki: kolekcje niezmienne, algebra, wzory, rozwiązania i równania stanu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.StateSpace;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The state equations ẋ = Ax + Bu and the output equation y = Cx + Du of a circuit (ELE-007, docs/MATH.md §13.5): the
/// state variables are the voltages of the capacitors and then the currents of the inductors; i_C and u_L are found by
/// replacing every capacitor with a voltage source x and every inductor with a current source x (superposition in the
/// node equations), then C·du_C/dt = i_C and L·di_L/dt = u_L. Checked by C(sI − A)⁻¹B + D = G(s).
/// </summary>
// Równania stanu i równanie wyjścia obwodu.
public sealed class CircuitStateSpace
{
    // Konstruktor prywatny: model powstaje w Of.
    private CircuitStateSpace(ImmutableArray<PassivePart> states, StateSpaceModel model)
    {
        // Elementy stanu.
        States = states;
        // Model.
        Model = model;
    }

    /// <summary>The parts whose voltage (capacitor) or current (inductor) is a state variable, in order.</summary>
    // Elementy zmiennych stanu (najpierw kondensatory, potem cewki).
    public ImmutableArray<PassivePart> States { get; }

    /// <summary>The model ẋ = Ax + Bu, y = Cx + Du.</summary>
    // Model w przestrzeni stanu.
    public StateSpaceModel Model { get; }

    /// <summary>The state space model of a correct circuit with at least one capacitor or inductor; a Polish message in the exception otherwise.</summary>
    // Model obwodu.
    public static CircuitStateSpace Of(Circuit circuit)
    {
        // Transmitancja sprawdza poprawność obwodu.
        _ = CircuitTransfer.Compute(circuit);
        // Zmienne stanu: kondensatory, potem cewki.
        ImmutableArray<PassivePart> states = [.. circuit.Parts.OfType<CapacitorPart>(), .. circuit.Parts.OfType<InductorPart>()];
        // Bez elementów reaktancyjnych.
        if (states.IsEmpty)
        {
            // Polski komunikat.
            throw new ArgumentException("Obwód nie ma kondensatorów ani cewek, więc nie ma zmiennych stanu. Wyjście jest proporcjonalne do wejścia.", nameof(circuit));
        }

        // Za dużo zmiennych stanu.
        if (states.Length > StateSpaceModel.MaxOrder)
        {
            // Polski komunikat.
            throw new ArgumentException($"Obwód ma {states.Length} zmiennych stanu, a program liczy najwyżej {StateSpaceModel.MaxOrder}. Uprość obwód.", nameof(circuit));
        }

        // Obwód zastępczy: kondensatory jako źródła napięcia, cewki jako źródła prądu.
        Circuit substituted = Substituted(circuit);
        // Pętla kondensatorów i źródeł napięcia.
        if (HasVoltageLoop(substituted))
        {
            // Polski komunikat.
            throw new ArgumentException("Obwód ma pętlę złożoną z samych kondensatorów i źródeł napięcia, więc napięcia kondensatorów są zależne (nie wszystkie są zmiennymi stanu). Dodaj rezystor w tej pętli albo zastąp kondensatory jednym.", nameof(circuit));
        }

        // Źródła: zmienne stanu i wejście.
        string[] sources = [.. states.Select(part => part.Name), circuit.InputSource!.Name];
        // Układy węzłowe dla każdego źródła równego 1.
        CircuitNodalSystem[] systems;
        // Układ osobliwy: przekrój cewek i źródeł prądu.
        try
        {
            // Każde źródło osobno (superpozycja).
            systems = [.. sources.Select(name => CircuitNodalSystem.Build(substituted.WithInput(name), eliminate: false))];
        }
        // Brak jednego rozwiązania.
        catch (ArgumentException)
        {
            // Polski komunikat.
            throw new ArgumentException("Obwód ma węzeł albo przekrój, do którego dochodzą same cewki i źródła prądu, więc prądy cewek są zależne (nie wszystkie są zmiennymi stanu). Dodaj rezystor przy tym węźle albo zastąp cewki jedną.", nameof(circuit));
        }

        // Pochodne stanu: wiersz dla każdego elementu, kolumna dla każdego źródła.
        RationalFunction[][] rates = [.. states.Select(part => systems.Select(system => Rate(circuit, part, system)).ToArray())];
        // Wyjście.
        RationalFunction[] output = [.. systems.Select(system => Quantity(circuit, circuit.Output!, system))];
        // Macierz A: kolumny stanów.
        RationalMatrix a = new(rates.Select(row => row.Take(states.Length)));
        // Macierz B: kolumna wejścia.
        RationalMatrix b = new(rates.Select(row => new[] { row[^1] }));
        // Macierz C.
        RationalMatrix c = new([output.Take(states.Length)]);
        // Macierz D.
        RationalMatrix d = new([new[] { output[^1] }]);
        // Model.
        return new CircuitStateSpace(states, new StateSpaceModel(a, b, c, d));
    }

    /// <summary>The name of a state variable: u_C for a capacitor, i_L for an inductor.</summary>
    // Nazwa zmiennej stanu.
    public static string StateName(PassivePart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Kondensator: napięcie; cewka: prąd.
        return (part is CapacitorPart ? "u_" : "i_") + part.Name;
    }

    /// <summary>The solution „Równania stanu” of a correct circuit.</summary>
    // Rozwiązanie krok po kroku.
    public static Solution Explain(Circuit circuit)
    {
        // Model.
        CircuitStateSpace space = Of(circuit);
        // Jedno oczko: tok z zajęć (ELE-024).
        if (CircuitLoopStateSpace.Explain(circuit, space) is { } loop)
        {
            // Rozwiązanie oczka.
            return loop;
        }

        // Model.
        StateSpaceModel model = space.Model;
        // Wejście.
        MathNode e = Symbol(circuit.InputSource!.Name);
        // Zmienne stanu.
        MathNode[] x = [.. space.States.Select((_, index) => (MathNode)new MathNode.Symbol("x", (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)))];
        // Kroki.
        List<SolutionStep> steps = [];
        // Krok 1: zmienne stanu i równania elementów.
        List<MathNode> first = [.. space.States.Select((part, index) => MathNode.EquationOf(x[index], Symbol(StateName(part))))];
        // Równania elementów.
        first.AddRange(space.States.Select(part => part is CapacitorPart
            ? MathNode.EquationOf(MathNode.ProductOf(Name(part), new MathNode.Derivative(Symbol(StateName(part)), 1)), new MathNode.Symbol("i", part.Name))
            : MathNode.EquationOf(MathNode.ProductOf(Name(part), new MathNode.Derivative(Symbol(StateName(part)), 1)), new MathNode.Symbol("u", part.Name))));
        // Opis.
        RichText states = new RichTextBuilder().AddText("Zmienne stanu to napięcia kondensatorów i prądy cewek (najpierw kondensatory, potem cewki). Ich pochodne dają równania elementów: C·du_C/dt = i_C oraz L·di_L/dt = u_L.").Build();
        // Krok.
        steps.Add(new SolutionStep(1, "Zmienne stanu", "circuit.state.variables", states, first, new CircuitSnapshot(circuit, Operator: false, string.Join(",", space.States.Select(part => part.Name)))));
        // Krok 2: prądy kondensatorów i napięcia cewek przez stan i wejście.
        MathNode[] through = [.. space.States.Select((part, row) => MathNode.EquationOf(
            new MathNode.Symbol(part is CapacitorPart ? "i" : "u", part.Name),
            Combination([.. Enumerable.Range(0, space.States.Length).Select(column => model.A[row, column] * part.Value)], model.B[row, 0] * part.Value, x, e)))];
        // Opis.
        RichText kirchhoff = new RichTextBuilder().AddText("Na chwilę zastępujemy każdy kondensator źródłem napięcia o wartości jego zmiennej stanu, a każdą cewkę źródłem prądu. Zostaje obwód z samymi rezystorami: z praw Kirchhoffa (metodą potencjałów węzłowych) wyrażamy prądy kondensatorów i napięcia cewek przez zmienne stanu i wejście.").Build();
        // Krok.
        steps.Add(new SolutionStep(2, "Prądy kondensatorów i napięcia cewek", "circuit.state.kirchhoff", kirchhoff, through));
        // Krok 3: równania stanu.
        MathNode[] equations = [.. space.States.Select((part, row) => MathNode.EquationOf(
            new MathNode.Derivative(x[row], 1),
            Combination([.. Enumerable.Range(0, space.States.Length).Select(column => model.A[row, column])], model.B[row, 0], x, e)))];
        // Równanie wyjścia.
        MathNode y = MathNode.EquationOf(Symbol(CircuitEquation.UnknownOf(circuit.Output!)), Combination([.. Enumerable.Range(0, space.States.Length).Select(column => model.C[0, column])], model.D[0, 0], x, e));
        // Opis.
        RichText divide = new RichTextBuilder().AddText("Dzielimy przez C albo L i dostajemy równania stanu; wyjście wyrażamy tak samo przez zmienne stanu i wejście (równanie wyjścia).").Build();
        // Krok.
        steps.Add(new SolutionStep(3, "Równania stanu i równanie wyjścia", "circuit.state.equations", divide, [.. equations, y]));
        // Krok 4: postać macierzowa.
        MathNode[] matrices =
        [
            MathNode.EquationOf(new MathNode.Text("A"), Matrix(model.A)),
            MathNode.EquationOf(new MathNode.Text("B"), Matrix(model.B)),
            MathNode.EquationOf(new MathNode.Text("C"), Matrix(model.C)),
            MathNode.EquationOf(new MathNode.Text("D"), Matrix(model.D)),
        ];
        // Opis.
        RichText form = new RichTextBuilder().AddText("Postać macierzowa: ẋ = A·x + B·u, y = C·x + D·u, gdzie u to wejście (źródło), a x to wektor zmiennych stanu.").Build();
        // Krok.
        steps.Add(new SolutionStep(4, "Postać macierzowa", "circuit.state.matrices", form, matrices));
        // Sprawdzenie: transmitancja.
        RationalFunction transfer = CircuitTransfer.Compute(circuit);
        // Z modelu.
        RationalFunction fromModel = model.Transfer()[0, 0];
        // Zgodne.
        bool same = transfer == fromModel;
        // Krok sprawdzenia.
        steps.Add(new SolutionStep(5, "Sprawdzenie: transmitancja z równań stanu", "circuit.state.check",
            new RichTextBuilder().AddText("Liczymy G(s) = C(sI − A)⁻¹B + D i porównujemy z transmitancją obwodu.").Build(),
            [MathNode.EquationOf(new MathNode.Text("C(sI − A)⁻¹B + D"), CircuitTransfer.Display(fromModel))],
            kind: StepKind.Check, verdict: same ? "Transmitancja z równań stanu jest równa transmitancji obwodu." : "Transmitancje się różnią: to błąd programu, zgłoś go razem z obwodem."));
        // Wynik.
        MathNode result = MathNode.RowOf(matrices);
        // Rozwiązanie.
        return new Solution("Równania stanu i równanie wyjścia obwodu", "Prawa Kirchhoffa i równania elementów", steps, result, same ? [] : ["Równania stanu nie zgadzają się z transmitancją. To błąd programu: zgłoś go razem z obwodem."], same ? ["transmitancja obwodu: C(sI − A)⁻¹B + D"] : []);
    }

    // Pochodna zmiennej stanu dla źródła równego 1: i_C/C albo u_L/L.
    private static RationalFunction Rate(Circuit circuit, PassivePart part, CircuitNodalSystem system) => part is CapacitorPart
        ? Quantity(circuit, CircuitOutput.CurrentOf(part.Name), system) / part.Value
        : Quantity(circuit, CircuitOutput.VoltageOf(part.Name), system) / part.Value;

    // Wielkość obwodu (napięcie albo prąd w oznaczeniach pierwotnych) z układu obwodu zastępczego.
    private static RationalFunction Quantity(Circuit circuit, CircuitOutput output, CircuitNodalSystem system)
    {
        // Napięcie między węzłami.
        if (output.Kind == OutputKind.NodeVoltage)
        {
            // Różnica potencjałów.
            return system.Potential(output.Plus) - system.Potential(output.Minus);
        }

        // Element w obwodzie pierwotnym.
        CircuitPart part = circuit.Find(output.Part!)!;
        // Napięcie elementu (strzałka jak w obwodzie pierwotnym).
        RationalFunction voltage = system.Potential(part.Plus) - system.Potential(part.Minus);
        // Napięcie.
        if (output.Kind == OutputKind.PartVoltage)
        {
            // Wynik.
            return voltage;
        }

        // Prąd według rodzaju elementu.
        return part switch
        {
            // Rezystor: prawo Ohma.
            ResistorPart resistor => voltage / resistor.Value,
            // Kondensator: prąd wpływa do plusa, a prąd źródła zastępczego z niego wypływa.
            CapacitorPart => -system.Output(CircuitOutput.CurrentOf(part.Name))!,
            // Cewka i źródło prądu: wartość źródła.
            InductorPart or CurrentSourcePart => part.Name == system.Circuit.InputSource!.Name ? RationalFunction.One : RationalFunction.Zero,
            // Źródło napięcia: prąd z układu.
            _ => system.Output(CircuitOutput.CurrentOf(part.Name))!,
        };
    }

    // Obwód zastępczy: kondensator → źródło napięcia (plus przy plusie), cewka → źródło prądu wpychające prąd do jej minusa.
    private static Circuit Substituted(Circuit circuit) =>
        Circuit.Of(circuit.Parts.Select(part => part switch
        {
            // Kondensator.
            CapacitorPart capacitor => (CircuitPart)new VoltageSourcePart(capacitor.Name, capacitor.Plus, capacitor.Minus),
            // Cewka: prąd płynie od plusa do minusa przez cewkę.
            InductorPart inductor => new CurrentSourcePart(inductor.Name, inductor.Minus, inductor.Plus),
            // Reszta bez zmian.
            _ => part,
        }), circuit.Output, circuit.InputSource!.Name);

    // Czy źródła napięcia (z kondensatorami) tworzą pętlę.
    private static bool HasVoltageLoop(Circuit circuit)
    {
        // Rodzice w zbiorach rozłącznych.
        Dictionary<int, int> parent = [];
        // Korzeń.
        int Root(int node)
        {
            // W górę.
            while (parent.TryGetValue(node, out int up) && up != node)
            {
                // Następny.
                node = up;
            }

            // Korzeń.
            return node;
        }

        // Każde źródło napięcia.
        foreach (VoltageSourcePart source in circuit.Parts.OfType<VoltageSourcePart>())
        {
            // Korzenie końców.
            int a = Root(source.Plus);
            // Drugi.
            int b = Root(source.Minus);
            // Pętla.
            if (a == b)
            {
                // Jest.
                return true;
            }

            // Łączymy.
            parent[a] = b;
        }

        // Brak pętli.
        return false;
    }

    // Kombinacja liniowa Σ aₖ·xₖ + b·e.
    private static MathNode Combination(RationalFunction[] coefficients, RationalFunction input, MathNode[] x, MathNode e)
    {
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każdy wyraz.
        foreach ((RationalFunction value, MathNode name) in coefficients.Zip(x).Append((input, e)))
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
            // Współczynnik.
            MathNode coefficient = CircuitTransfer.Display(magnitude);
            // Wyraz.
            terms.Add(new MathNode.SumTerm(negative, magnitude == RationalFunction.One ? name : MathNode.ProductOf(coefficient is MathNode.Sum ? new MathNode.Group(coefficient) : coefficient, name)));
        }

        // Pusta: 0; jeden dodatni wyraz sam.
        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero) : terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    // Symbol z napisu „u_C”.
    private static MathNode Symbol(string text) => text.Split('_', 2) is [string letter, string index] ? new MathNode.Symbol(letter, index) : new MathNode.Symbol(text);

    // Nazwa elementu jako symbol wartości.
    private static MathNode Name(PassivePart part) => Algebra.Symbol.TryCreate(part.Name, out Algebra.Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(part.Name);

    // Macierz wzorów.
    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(row => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(column => CircuitTransfer.Display(matrix[row, column]))))));
}
