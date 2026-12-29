// Biblioteki: kolekcje niezmienne, algebra, wzory, równania, funkcje czasu i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The input-output differential equation of a circuit (ELE-005, docs/MATH.md §13.3):
/// aₙ·y⁽ⁿ⁾ + … + a₁·y′ + a₀·y = bₘ·e⁽ᵐ⁾ + … + b₀·e, with a₀ = 1 when possible (RC·u_C′ + u_C = e). For a single loop
/// <see cref="Explain"/> derives it as in the classes (Kirchhoff's voltage law, the common current, the equations of the
/// parts); for other circuits from the transfer function, M(s)·Y(s) = L(s)·E(s) → M(d/dt)y = L(d/dt)e.
/// </summary>
// Równanie różniczkowe wejścia-wyjścia obwodu.
public sealed class CircuitEquation
{
    // Konstruktor prywatny: równanie powstaje w Of.
    private CircuitEquation(string unknown, string input, ImmutableArray<RationalFunction> output, ImmutableArray<RationalFunction> right)
    {
        // Nazwa wyjścia.
        Unknown = unknown;
        // Nazwa wejścia.
        Input = input;
        // Współczynniki wyjścia.
        OutputCoefficients = output;
        // Współczynniki wejścia.
        InputCoefficients = right;
    }

    /// <summary>The name of the output, e.g. u_C or i_L.</summary>
    // Nazwa wyjścia (u_C, i_L).
    public string Unknown { get; }

    /// <summary>The name of the input source, e.g. e.</summary>
    // Nazwa wejścia (e).
    public string Input { get; }

    /// <summary>a₀, a₁, …, aₙ: the coefficients of y, y′, … (from the lowest derivative).</summary>
    // Współczynniki przy y, y′, … (od najniższej pochodnej).
    public ImmutableArray<RationalFunction> OutputCoefficients { get; }

    /// <summary>b₀, b₁, …, bₘ: the coefficients of e, e′, ….</summary>
    // Współczynniki przy e, e′, ….
    public ImmutableArray<RationalFunction> InputCoefficients { get; }

    /// <summary>The order of the equation (0 for a circuit without inductors and capacitors).</summary>
    // Rząd równania.
    public int Order => OutputCoefficients.Length - 1;

    /// <summary>The time constant T of a first-order equation T·y′ + y = …, or null.</summary>
    // Stała czasowa równania pierwszego rzędu.
    public RationalFunction? TimeConstant => Order == 1 && OutputCoefficients[0] == RationalFunction.One ? OutputCoefficients[1] : null;

    /// <summary>The equation of the circuit (from its transfer function).</summary>
    // Równanie obwodu z transmitancji.
    public static CircuitEquation Of(Circuit circuit)
    {
        // Transmitancja (sprawdza obwód).
        RationalFunction transfer = CircuitTransfer.Compute(circuit);
        // Równanie z transmitancji.
        return FromTransfer(UnknownOf(circuit.Output!), circuit.InputSource!.Name, transfer);
    }

    /// <summary>The equation M(d/dt)y = L(d/dt)e of G(s) = L(s)/M(s), with a₀ = 1 (or aₙ = 1 when a₀ = 0).</summary>
    // Równanie z transmitancji.
    public static CircuitEquation FromTransfer(string unknown, string input, RationalFunction transfer)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(transfer);
        // Współczynniki mianownika od najniższej potęgi s.
        RationalFunction[] output = Ascending(transfer.Denominator);
        // Licznika.
        RationalFunction[] right = Ascending(transfer.Numerator);
        // Dzielnik: współczynnik przy y albo przy najwyższej pochodnej.
        RationalFunction scale = output[0].IsZero ? output[^1] : output[0];
        // Równanie.
        return new CircuitEquation(unknown, input, [.. output.Select(value => value / scale)], [.. right.Select(value => value / scale)]);
    }

    /// <summary>The transfer function L(s)/M(s) read back from the equation.</summary>
    // Transmitancja odczytana z równania.
    public RationalFunction Transfer() => Polynomial(InputCoefficients) / Polynomial(OutputCoefficients);

    /// <summary>The equation for a given input e(t), ready for <see cref="OdeSolver"/> (the derivatives of e computed for t &gt; 0); null for order 0 or an input with impulses or delays.</summary>
    // Równanie dla danego wymuszenia (dla OdeSolver).
    public LinearOde? ToOde(TimeExpr forcing)
    {
        // Wymuszenie musi być podane.
        ArgumentNullException.ThrowIfNull(forcing);
        // Bez pochodnych nie ma równania różniczkowego.
        if (Order < 1)
        {
            // Brak.
            return null;
        }

        // Prawa strona: Σ bₖ·e⁽ᵏ⁾.
        TimeExpr right = InputCoefficients.Select((value, order) => forcing.Derivative(order).Times(value)).Aggregate(TimeExpr.Zero, (sum, term) => sum + term);
        // Wyrazy prawej strony.
        if (right.ToTerms() is not { } terms)
        {
            // Impulsy i opóźnienia nie wchodzą.
            return null;
        }

        // Lewa strona: aₖ·y⁽ᵏ⁾.
        OdeTerm[] left = [.. OutputCoefficients.Select((value, order) => new OdeTerm(value, order, null)).Where(term => !term.Coefficient.IsZero)];
        // Równanie.
        return new LinearOde(Unknown, left, terms.Select(term => ParamValue.IsNegative(term.Coefficient)
            // Znak w współczynniku wyrazu, funkcja dodatnia (jak z parsera: „= u₀ − u₀e^(…)”).
            ? new OdeTerm(-RationalFunction.One, 0, term.WithCoefficient(-term.Coefficient))
            // Dodatni bez zmian.
            : new OdeTerm(RationalFunction.One, 0, term)));
    }

    /// <summary>The equation as a formula: the highest derivative first (LC·u_R″ + RC·u_R′ + u_R = RC·e′).</summary>
    // Równanie jako wzór.
    public MathNode ToMathNode() => MathNode.EquationOf(Side(OutputCoefficients, Unknown), Side(InputCoefficients, Input));

    /// <summary>The solution „Równanie różniczkowe wejścia-wyjścia” of a correct circuit.</summary>
    // Rozwiązanie krok po kroku.
    public static Solution Explain(Circuit circuit)
    {
        // Równanie z transmitancji (sprawdza obwód).
        CircuitEquation equation = Of(circuit);
        // Kroki.
        List<SolutionStep> steps = [];
        // Oczko: tok z prawa napięciowego.
        bool loop = LoopOf(circuit) is { } parts && LoopSteps(circuit, parts, equation, steps);
        // Inny obwód: z transmitancji.
        if (!loop)
        {
            // Kroki z transmitancji.
            TransferSteps(circuit, steps);
        }

        // Postać końcowa i stała czasowa.
        RichTextBuilder text = new RichTextBuilder().AddText("Porządkujemy równanie: po lewej wyjście i jego pochodne od najwyższej, po prawej wymuszenie i jego pochodne; współczynnik przy samym wyjściu równy 1. ");
        // Stała czasowa.
        if (equation.TimeConstant is { } constant)
        {
            // Opis T.
            text.AddText($"Równanie pierwszego rzędu ma postać T·y′ + y = …, gdzie T = {TextFormatter.Format(CircuitTransfer.Display(constant))} to stała czasowa obwodu: po czasie T odpowiedź skokowa osiąga 63% wartości ustalonej.");
        }

        // Krok wyniku.
        steps.Add(new SolutionStep(steps.Count + 1, "Równanie wejścia-wyjścia", "circuit.equation.result", text.Build(), [equation.ToMathNode()]));
        // Sprawdzenie: transmitancja z równania.
        RationalFunction transfer = CircuitTransfer.Compute(circuit);
        // Zgodne.
        bool same = equation.Transfer() == transfer;
        // Krok sprawdzenia.
        steps.Add(new SolutionStep(steps.Count + 1, "Sprawdzenie: transmitancja z równania", "circuit.equation.check",
            new RichTextBuilder().AddText("Zamieniamy pochodne na mnożenie przez s (warunki zerowe) i odczytujemy G(s) = L(s)/M(s); porównujemy z transmitancją obwodu.").Build(),
            [MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), CircuitTransfer.Display(equation.Transfer()))],
            kind: StepKind.Check, verdict: same ? "Transmitancja z równania jest równa transmitancji obwodu." : "Transmitancje się różnią: to błąd programu, zgłoś go razem z obwodem."));
        // Rozwiązanie.
        return new Solution($"Równanie różniczkowe wejścia-wyjścia dla {TextFormatter.Format(LinearOde.SymbolOf(equation.Unknown))}", loop ? "Prawo napięciowe Kirchhoffa" : "Z transmitancji", steps, equation.ToMathNode(), same ? [] : ["Równanie nie zgadza się z transmitancją. To błąd programu: zgłoś go razem z obwodem."], same ? ["transmitancja obwodu"] : []);
    }

    /// <summary>The name of the output as an unknown: u_C, i_L or u_12.</summary>
    // Nazwa niewiadomej wyjścia.
    public static string UnknownOf(CircuitOutput output)
    {
        // Wyjście musi być podane.
        ArgumentNullException.ThrowIfNull(output);
        // Z nazwy transformaty małą literą.
        string name = CircuitTransfer.OutputName(output);
        // u_C, i_L.
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    // Kroki z transmitancji.
    private static void TransferSteps(Circuit circuit, List<SolutionStep> steps)
    {
        // Transmitancja.
        RationalFunction transfer = CircuitTransfer.Compute(circuit);
        // Nazwy.
        MathNode y = LinearOde.SymbolOf(CircuitTransfer.OutputName(circuit.Output!));
        // Wejście.
        MathNode e = LinearOde.SymbolOf(CircuitTransfer.InputName(circuit.InputSource!));
        // Krok 1: transmitancja.
        steps.Add(new SolutionStep(1, "Transmitancja obwodu", "circuit.equation.transfer",
            new RichTextBuilder().AddText("Transmitancję obwodu G(s) = L(s)/M(s) liczymy metodą operatorową (rozwiązanie „Transmitancja operatorowa”).").Build(),
            [MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), new MathNode.Fraction(Of(y), Of(e)), CircuitTransfer.Display(transfer))]));
        // Krok 2: mnożenie na krzyż.
        steps.Add(new SolutionStep(2, "Od transmitancji do równania", "circuit.equation.operator",
            new RichTextBuilder().AddText("Mnożymy na krzyż: M(s)·Y(s) = L(s)·E(s). Przy zerowych warunkach początkowych mnożenie przez sᵏ odpowiada k-tej pochodnej, więc M(d/dt)y = L(d/dt)e.").Build(),
            [MathNode.EquationOf(MathNode.ProductOf(new MathNode.Group(CircuitTransfer.PolynomialNode(transfer.Denominator)), Of(y)), MathNode.ProductOf(new MathNode.Group(CircuitTransfer.PolynomialNode(transfer.Numerator)), Of(e)))]));
        // Lokalnie: Y(s), E(s).
        static MathNode Of(MathNode name) => new MathNode.Function(TextFormatter.Format(name), new MathNode.Symbol("s"));
    }

    // Kroki dla jednego oczka; false, gdy wyjście nie pasuje do toku z oczkiem.
    private static bool LoopSteps(Circuit circuit, IReadOnlyList<(PassivePart Part, int Sign)> parts, CircuitEquation equation, List<SolutionStep> steps)
    {
        // Wyjście.
        CircuitOutput output = circuit.Output!;
        // Element wyjścia w oczku.
        if (output.Kind == OutputKind.NodeVoltage || parts.FirstOrDefault(item => item.Part.Name == output.Part) is not { Part: not null } target)
        {
            // Tok z oczkiem tylko dla elementu biernego.
            return false;
        }

        // Wyrazy: rząd pochodnej wyjścia i współczynnik dla każdego elementu.
        List<(int Order, RationalFunction Value, PassivePart Part)> terms = [.. parts.Select(item => Term(item.Part, target.Part, target.Sign, output.Kind) is var term ? (term.Order, term.Value, item.Part) : default)];
        // Transmitancja z oczka: E = Σ cₖ·sᵏ·Y, więc G = 1/Σ cₖ·sᵏ.
        RationalFunction fromLoop = terms.Aggregate(RationalFunction.Zero, (sum, term) => sum + (term.Value * RationalFunction.Of(Symbol.S).Pow(term.Order))).Inverse();
        // Niezgodny tok (np. nietypowe strzałki): zostaje metoda z transmitancji.
        if (fromLoop != equation.Transfer())
        {
            // Bez kroków z oczkiem.
            return false;
        }

        // Źródło.
        CircuitPart source = circuit.InputSource!;
        // Nazwa wejścia.
        MathNode e = LinearOde.SymbolOf(source.Name);
        // Prąd oczka.
        MathNode i = new MathNode.Symbol("i");
        // Wyjście.
        MathNode y = LinearOde.SymbolOf(equation.Unknown);
        // Krok 1: prawo napięciowe.
        MathNode kvl = MathNode.EquationOf(e, MathNode.SumOf(parts.Select(item => new MathNode.SumTerm(item.Sign < 0, Voltage(item.Part)))));
        // Opis.
        RichText law = new RichTextBuilder().AddText("Obwód ma jedno oczko, więc przez wszystkie elementy płynie ten sam prąd i. Obiegamy oczko zgodnie z prądem: napięcie źródła jest równe sumie napięć na elementach (prawo napięciowe Kirchhoffa); napięcie ze strzałką przeciwną do obiegu ma minus.").Build();
        // Krok.
        steps.Add(new SolutionStep(1, "Prawo napięciowe Kirchhoffa", "circuit.equation.kvl", law, [kvl], new CircuitSnapshot(circuit, Operator: false)));
        // Krok 2: równania elementów i prąd z wyjścia.
        List<MathNode> laws = [.. parts.Select(item => MathNode.EquationOf(Signed(Voltage(item.Part), item.Sign), ElementLaw(item.Part, i)))];
        // Prąd przez wyjście.
        MathNode current = output.Kind == OutputKind.PartCurrent
            ? Signed(y, target.Sign)
            : target.Part switch
            {
                // Rezystor: i = u_R/R.
                ResistorPart => new MathNode.Fraction(Signed(y, target.Sign), Name(target.Part)),
                // Kondensator: i = C·u_C′.
                CapacitorPart => MathNode.ProductOf(Name(target.Part), Signed(new MathNode.Derivative(y, 1), target.Sign)),
                // Cewka: i′ = u_L/L.
                _ => new MathNode.Fraction(Signed(y, target.Sign), Name(target.Part)),
            };
        // Wzór prądu.
        laws.Add(MathNode.EquationOf(target.Part is InductorPart && output.Kind != OutputKind.PartCurrent ? new MathNode.Derivative(i, 1) : i, current));
        // Opis.
        RichText elements = new RichTextBuilder().AddText("Równania elementów: u_R = R·i, u_L = L·i′, i = C·u_C′. Z równania elementu wyjściowego wyrażamy prąd i przez wyjście, a potem napięcia pozostałych elementów przez wyjście.").Build();
        // Krok.
        steps.Add(new SolutionStep(2, "Prąd oczka i równania elementów", "circuit.equation.elements", elements, laws));
        // Najniższy rząd (całka, gdy ujemny).
        int lowest = terms.Min(term => term.Order);
        // Napięcia przez wyjście.
        List<MathNode> through = [.. terms.Select(term => MathNode.EquationOf(Voltage(term.Part), Times(term.Value * Sign(parts, term.Part), Derivative(y, term.Order))))];
        // Prawo napięciowe w wyjściu.
        through.Add(MathNode.EquationOf(e, MathNode.SumOf(terms.OrderByDescending(term => term.Order).Select(term => new MathNode.SumTerm(false, Times(term.Value, Derivative(y, term.Order)))))));
        // Opis.
        RichTextBuilder substitute = new RichTextBuilder().AddText("Podstawiamy napięcia elementów do prawa napięciowego.");
        // Całki: różniczkujemy.
        if (lowest < 0)
        {
            // Opis.
            substitute.AddText($" Napięcie kondensatora jest całką prądu, więc różniczkujemy całe równanie {-lowest} raz{(lowest < -1 ? "y" : string.Empty)}: po prawej stronie pojawia się pochodna wymuszenia.");
        }

        // Krok.
        steps.Add(new SolutionStep(3, "Eliminacja prądu", "circuit.equation.eliminate", substitute.Build(), through));
        // Tok z oczkiem się udał.
        return true;
    }

    // Wyraz elementu w prawie napięciowym wyrażony przez wyjście: rząd pochodnej wyjścia i współczynnik.
    private static (int Order, RationalFunction Value) Term(PassivePart part, PassivePart target, int targetSign, OutputKind kind)
    {
        // Prąd oczka przez wyjście: i = c·y⁽ᵏ⁾.
        (int order, RationalFunction value) = kind == OutputKind.PartCurrent
            ? (0, RationalFunction.One)
            : target switch
            {
                // i = u_R/R.
                ResistorPart => (0, target.Value.Inverse()),
                // i = C·u_C′.
                CapacitorPart => (1, target.Value),
                // i = (1/L)∫u_L.
                _ => (-1, target.Value.Inverse()),
            };
        // Znak strzałki wyjścia.
        value *= RationalFunction.Constant(targetSign);
        // Napięcie elementu (zgodnie z obiegiem) przez prąd.
        return part switch
        {
            // R·i.
            ResistorPart => (order, part.Value * value),
            // L·i′.
            InductorPart => (order + 1, part.Value * value),
            // (1/C)∫i.
            _ => (order - 1, value / part.Value),
        };
    }

    // Znak elementu w oczku.
    private static int Sign(IReadOnlyList<(PassivePart Part, int Sign)> parts, PassivePart part) => parts.First(item => item.Part.Name == part.Name).Sign;

    /// <summary>The passive parts of a single loop with one voltage source, from its plus terminal, with +1 when the loop enters the part at its plus terminal; null for other circuits.</summary>
    // Elementy jednego oczka ze znakiem (+1, gdy obieg zgodny z prądem idzie od plusa do minusa); null, gdy obwód nie jest jednym oczkiem ze źródłem napięcia.
    public static IReadOnlyList<(PassivePart Part, int Sign)>? LoopOf(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Wejście musi być źródłem napięcia i jedynym źródłem.
        if (circuit.InputSource is not VoltageSourcePart source || circuit.Sources.Length != 1)
        {
            // Nie oczko.
            return null;
        }

        // Każdy węzeł ma dokładnie dwa końce elementów.
        if (circuit.Nodes.Any(node => circuit.Parts.Count(part => part.Plus == node) + circuit.Parts.Count(part => part.Minus == node) != 2))
        {
            // Nie oczko.
            return null;
        }

        // Obieg od plusa źródła.
        List<(PassivePart Part, int Sign)> parts = [];
        // Węzeł bieżący.
        int node = source.Plus;
        // Poprzedni element.
        CircuitPart previous = source;
        // Idziemy do minusa źródła.
        while (node != source.Minus || parts.Count == 0)
        {
            // Następny element w węźle.
            CircuitPart next = circuit.Parts.First(part => part != previous && part.Touches(node));
            // Wróciliśmy do źródła przed jego minusem: nie jedno oczko.
            if (next is not PassivePart passive)
            {
                // Nie oczko.
                return null;
            }

            // Znak: wchodzimy od plusa elementu.
            parts.Add((passive, passive.Plus == node ? 1 : -1));
            // Drugi koniec.
            node = passive.Plus == node ? passive.Minus : passive.Plus;
            // Dalej.
            previous = passive;
        }

        // Wszystkie elementy bierne w oczku.
        return parts.Count == circuit.Parts.Length - 1 ? parts : null;
    }

    // Równanie elementu: R·i, L·i′, (1/C)∫i dt.
    private static MathNode ElementLaw(PassivePart part, MathNode i) => part switch
    {
        // Rezystor.
        ResistorPart => MathNode.ProductOf(Name(part), i),
        // Cewka.
        InductorPart => MathNode.ProductOf(Name(part), new MathNode.Derivative(i, 1)),
        // Kondensator.
        _ => MathNode.ProductOf(new MathNode.Fraction(new MathNode.Number(BigRational.One), Name(part)), new MathNode.Text("∫"), i, new MathNode.Text("dt")),
    };

    // Napięcie elementu u_nazwa.
    private static MathNode Voltage(PassivePart part) => new MathNode.Symbol("u", part.Name);

    // Nazwa elementu jako symbol.
    private static MathNode Name(PassivePart part) => Symbol.TryCreate(part.Name, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(part.Name);

    // Ze znakiem minus, gdy strzałka przeciwna.
    private static MathNode Signed(MathNode node, int sign) => sign < 0 ? MathNode.Negate(node) : node;

    // Pochodna (rząd ujemny: całka).
    private static MathNode Derivative(MathNode y, int order) =>
        order switch { 0 => y, > 0 => new MathNode.Derivative(y, order), _ => MathNode.RowOf(new MathNode.Text("∫"), y, new MathNode.Text("dt")) };

    // Współczynnik razy wyraz (1 i −1 bez liczby).
    private static MathNode Times(RationalFunction value, MathNode node)
    {
        // Jedynka.
        if (value == RationalFunction.One)
        {
            // Sam wyraz.
            return node;
        }

        // Minus jedynka.
        if (value == -RationalFunction.One)
        {
            // Z minusem.
            return MathNode.Negate(node);
        }

        // Współczynnik.
        MathNode coefficient = CircuitTransfer.Display(value);
        // Iloczyn z nawiasem przy sumie albo ułamku.
        return MathNode.ProductOf(coefficient is MathNode.Sum or MathNode.Fraction ? new MathNode.Group(coefficient) : coefficient, node);
    }

    // Strona równania: wyrazy od najwyższej pochodnej.
    private static MathNode Side(ImmutableArray<RationalFunction> coefficients, string name)
    {
        // Symbol.
        MathNode y = LinearOde.SymbolOf(name);
        // Wyrazy niezerowe od najwyższej pochodnej.
        List<MathNode.SumTerm> terms = [];
        // Od najwyższej.
        for (int order = coefficients.Length - 1; order >= 0; order--)
        {
            // Współczynnik.
            RationalFunction value = coefficients[order];
            // Zero pomijamy.
            if (value.IsZero)
            {
                // Dalej.
                continue;
            }

            // Ujemny: minus na zewnątrz.
            bool negative = Negative(value);
            // Wyraz.
            terms.Add(new MathNode.SumTerm(negative, Times(negative ? -value : value, Derivative(y, order))));
        }

        // Pusta strona to 0; jeden dodatni wyraz sam.
        return terms.Count == 0 ? new MathNode.Number(BigRational.Zero) : terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    // Czy współczynnik jest „ujemny” (cały licznik z minusem przy dodatnim mianowniku).
    private static bool Negative(RationalFunction value) => value.Numerator.Terms.All(term => term.Coefficient.Sign < 0);

    // Współczynniki wielomianu w s od najniższej potęgi.
    private static RationalFunction[] Ascending(Polynomial polynomial) =>
        [.. polynomial.CoefficientsIn(Symbol.S).Reverse().Select(RationalFunction.FromPolynomial)];

    // Wielomian w s ze współczynników od najniższej potęgi.
    private static RationalFunction Polynomial(ImmutableArray<RationalFunction> coefficients) =>
        coefficients.Select((value, power) => value * RationalFunction.Of(Symbol.S).Pow(power)).Aggregate(RationalFunction.Zero, (sum, term) => sum + term);
}
