// Biblioteki: kolekcje niezmienne, algebra, wzory, nazwy równań i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The transfer function of a single loop as in the classes (ELE-022): Kirchhoff's voltage law e(t) = u_C + u_R + u_L along the
/// current, the equations of the parts through the output (i = u_R/R, u_L = L/R·du_R/dt, du_C/dt = u_R/(CR)), the derivative of
/// the whole law when there is a capacitor, the transform with zero initial values and G(s) = Y(s)/E(s) with the coefficients
/// as fractions (s/(L/R·s² + s + 1/(CR))); the result is checked with the impedances of the circuit.
/// </summary>
// Transmitancja jednego oczka tokiem z zajęć.
public static class CircuitLoopTransfer
{
    // Nazwa metody.
    private const string MethodName = "Prawo napięciowe Kirchhoffa";

    /// <summary>The solution for a single loop whose parts all follow the loop and whose output is a part of it; otherwise null.</summary>
    // Rozwiązanie albo null, gdy obwód nie jest takim oczkiem.
    public static Solution? Explain(Circuit circuit)
    {
        // Model oczka albo null.
        if (ModelOf(circuit) is not { } model)
        {
            // Inny obwód.
            return null;
        }

        // Elementy po kolei.
        PassivePart[] parts = [.. model.Parts];
        // Element wyjściowy.
        PassivePart target = model.Target;
        // Wyjście.
        CircuitOutput output = model.Output;
        // Wyrazy oczka przez wyjście.
        (PassivePart Part, int Order, RationalFunction Value)[] terms = [.. model.Terms];
        // Ile razy różniczkujemy prawo napięciowe.
        int shift = model.Shift;
        // Mianownik transmitancji.
        RationalFunction denominator = model.Denominator;
        // G(s).
        RationalFunction transfer = model.Transfer;
        // Wynik sprawdzający (impedancje i węzły): ten sam, bo model sprawdza zgodność.
        RationalFunction check = model.Transfer;
        // Wejście.
        CircuitPart source = circuit.InputSource!;
        // e.
        MathNode e = LinearOde.SymbolOf(source.Name);
        // Wyjście y.
        MathNode y = LinearOde.SymbolOf(CircuitEquation.UnknownOf(output));
        // Kroki.
        List<SolutionStep> steps = [];
        // Krok 1: prawo napięciowe.
        MathNode law = MathNode.EquationOf(new MathNode.Function(FunctionName(source.Name), T), MathNode.SumOf(parts.Select(part => new MathNode.SumTerm(false, VoltageOf(part)))));
        // Opis.
        RichText lawText = new RichTextBuilder()
            .AddText($"Wejście: {TextFormatter.Format(e)}(t), wyjście: {TextFormatter.Format(y)}(t). ")
            .AddText("Obwód ma jedno oczko, więc przez wszystkie elementy płynie ten sam prąd i. Obchodzimy oczko zgodnie z prądem: napięcie źródła jest równe sumie napięć na elementach (prawo napięciowe Kirchhoffa).").Build();
        // Krok.
        steps.Add(new SolutionStep(1, "Prawo napięciowe Kirchhoffa", "circuit.loop.kvl", lawText, [law], new CircuitSnapshot(circuit, Operator: false)));
        // Krok 2: równania elementów przez wyjście.
        List<MathNode> laws = [CurrentLaw(target, output.Kind, y)];
        // Pozostałe elementy.
        foreach ((PassivePart part, int order, RationalFunction value) in terms.Where(term => term.Part.Name != target.Name || output.Kind == OutputKind.PartCurrent))
        {
            // Rząd pochodnej napięcia: tyle, żeby nie było całki.
            int lift = Math.Max(0, -order);
            // u⁽ᵐ⁾ = prawo elementu = przez wyjście.
            laws.Add(MathNode.EquationOf(Leibniz(VoltageOf(part), lift), PartLaw(part, lift), Over(value, Leibniz(y, order + lift))));
        }

        // Opis.
        RichText elementsText = new RichTextBuilder().AddText("Równania elementów: u_R = R·i, u_L = L·di/dt, i = C·du_C/dt. Z równania elementu wyjściowego wyrażamy prąd i przez wyjście, a potem napięcia pozostałych elementów przez wyjście.").Build();
        // Krok.
        steps.Add(new SolutionStep(2, "Równania elementów", "circuit.loop.elements", elementsText, laws));
        // Krok 3: podstawienie (z pochodną, gdy jest całka).
        MathNode left = Leibniz(new MathNode.Function(FunctionName(source.Name), T), shift);
        // Suma pochodnych napięć.
        MathNode voltages = MathNode.SumOf(parts.Select(part => new MathNode.SumTerm(false, Leibniz(VoltageOf(part), shift))));
        // Suma przez wyjście.
        MathNode through = MathNode.SumOf(terms.Select(term => new MathNode.SumTerm(false, Over(term.Value, Leibniz(y, term.Order + shift)))));
        // Opis.
        RichTextBuilder substituteText = new();
        // Z pochodną.
        if (shift > 0)
        {
            // Opis różniczkowania.
            substituteText.AddText(shift == 1
                ? "Napięcie kondensatora jest całką prądu, więc różniczkujemy obie strony prawa napięciowego i podstawiamy równania elementów. Po lewej stronie jest pochodna wymuszenia."
                : $"Napięcie kondensatora jest całką prądu, więc różniczkujemy obie strony prawa napięciowego {shift} razy i podstawiamy równania elementów.");
        }
        // Bez pochodnej.
        else
        {
            // Opis podstawienia.
            substituteText.AddText("Podstawiamy równania elementów do prawa napięciowego: dostajemy równanie różniczkowe wejścia-wyjścia.");
        }

        // Krok.
        steps.Add(new SolutionStep(3, shift > 0 ? "Pochodna prawa napięciowego" : "Równanie wejścia-wyjścia", "circuit.loop.equation", substituteText.Build(), [shift > 0 ? MathNode.EquationOf(left, voltages, through) : MathNode.EquationOf(left, through)]));
        // Transformaty.
        MathNode es = new MathNode.Function(CircuitTransfer.InputName(source), new MathNode.Symbol("s"));
        // Y(s).
        MathNode ys = new MathNode.Function(CircuitTransfer.OutputName(output), new MathNode.Symbol("s"));
        // Krok 4: transformata przy zerowych warunkach.
        MathNode transformed = MathNode.EquationOf(SPower(shift, es), MathNode.SumOf(terms.Select(term => new MathNode.SumTerm(false, Times(term.Value, SPower(term.Order + shift, ys))))));
        // Opis.
        RichText transformText = new RichTextBuilder().AddText("Transmitancję liczymy przy zerowych warunkach początkowych, więc pochodna przechodzi w mnożenie przez s: ℒ{dⁿy/dtⁿ} = sⁿ·Y(s).").Build();
        // Krok.
        steps.Add(new SolutionStep(4, "Transformata Laplace’a", "circuit.loop.transform", transformText, [transformed]));
        // Krok 5: wyłączenie wyjścia przed nawias.
        MathNode bracket = new MathNode.Group(SPolynomial(denominator));
        // Wzór.
        MathNode factored = MathNode.EquationOf(MathNode.ProductOf(ys, bracket), SPower(shift, es));
        // Krok.
        steps.Add(new SolutionStep(5, "Wyłączamy wyjście przed nawias", "circuit.loop.factor", new RichTextBuilder().AddText($"Po prawej stronie zostawiamy wymuszenie, a {CircuitTransfer.OutputName(output)}(s) wyłączamy przed nawias.").Build(), [factored]));
        // Krok 6: transmitancja.
        MathNode result = MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), new MathNode.Fraction(ys, es), new MathNode.Fraction(SPolynomial(S.Pow(shift)), SPolynomial(denominator)));
        // Krok.
        steps.Add(new SolutionStep(6, "Transmitancja operatorowa", "circuit.loop.transfer", new RichTextBuilder().AddText("Transmitancja to stosunek transformaty wyjścia do transformaty wejścia przy zerowych warunkach początkowych.").Build(), [result]));
        // Krok 7: sprawdzenie impedancjami.
        steps.Add(new SolutionStep(7, "Sprawdzenie: impedancje elementów", "circuit.loop.check",
            new RichTextBuilder().AddText("Liczymy transmitancję drugi raz z impedancji Z_R = R, Z_L = sL, Z_C = 1/(sC) (dzielnik napięcia albo potencjały węzłowe) i porównujemy po sprowadzeniu do wspólnego mianownika.").Build(),
            [MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), CircuitTransfer.Display(check))],
            new CircuitSnapshot(circuit, Operator: true, output.Part ?? string.Empty), kind: StepKind.Check, verdict: "Wyniki obu metod są równe."));
        // Rozwiązanie.
        return new Solution($"Transmitancja operatorowa G(s) = {CircuitTransfer.OutputName(output)}(s)/{CircuitTransfer.InputName(source)}(s)", MethodName, steps, result, [], ["impedancje elementów"]);
    }

    /// <summary>The single loop of the circuit through its output (parts, their voltages as c·y⁽ᵏ⁾, derivatives of the law, G(s)); null for other circuits.</summary>
    // Model oczka: elementy, wyrazy przez wyjście, przesunięcie i transmitancja; null dla innych obwodów.
    internal static LoopModel? ModelOf(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Oczko z elementami zgodnymi z obiegiem.
        if (CircuitEquation.LoopOf(circuit) is not { } loop || loop.Any(item => item.Sign < 0))
        {
            // Inny obwód.
            return null;
        }

        // Wyjście: napięcie albo prąd elementu oczka.
        if (circuit.Output is not { Kind: OutputKind.PartVoltage or OutputKind.PartCurrent } output || loop.FirstOrDefault(item => item.Part.Name == output.Part).Part is not { } target)
        {
            // Inne wyjście.
            return null;
        }

        // Elementy po kolei.
        PassivePart[] parts = [.. loop.Select(item => item.Part)];
        // Prąd przez wyjście: i⁽ᵏ⁾ = c·y (rząd prądu może być ujemny dla cewki).
        (int currentOrder, RationalFunction currentValue) = Current(target, output.Kind);
        // Napięcie każdego elementu przez wyjście: rząd pochodnej wyjścia i współczynnik.
        (PassivePart Part, int Order, RationalFunction Value)[] terms = [.. parts.Select(part => Voltage(part, currentOrder, currentValue) is var term ? (part, term.Order, term.Value) : default)];
        // Ile razy różniczkujemy prawo napięciowe (całka napięcia kondensatora).
        int shift = Math.Max(0, -terms.Min(term => term.Order));
        // Transmitancja z oczka: sᵏ·E = Σ c·s^(rząd+k)·Y.
        RationalFunction denominator = terms.Aggregate(RationalFunction.Zero, (sum, term) => sum + (term.Value * S.Pow(term.Order + shift)));
        // G(s).
        RationalFunction transfer = S.Pow(shift) / denominator;
        // Inny wynik niż z impedancji: tok z oczka się nie nadaje (zostaje metoda ogólna).
        if (transfer != CircuitTransfer.Compute(circuit))
        {
            // Bez tego toku.
            return null;
        }

        // Model.
        return new LoopModel(circuit.InputSource!, output, target, [.. parts], [.. terms], shift, denominator, transfer);
    }

    /// <summary>
    /// A single loop with every passive part turned along the loop current (its plus where the current enters), so that
    /// Kirchhoff's law has only pluses (e = u_R + u_L + u_C, as in the classes); other circuits stay as they are.
    /// </summary>
    // Oczko z elementami zgodnymi z obiegiem (same plusy w prawie napięciowym).
    public static Circuit AlongTheLoop(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Elementy przeciwne do obiegu.
        HashSet<string> reversed = CircuitEquation.LoopOf(circuit) is { } loop ? [.. loop.Where(item => item.Sign < 0).Select(item => item.Part.Name)] : [];
        // Nic do odwrócenia.
        if (reversed.Count == 0)
        {
            // Bez zmian.
            return circuit;
        }

        // Odwrócone zaciski (element bierny jest symetryczny, zmienia się tylko strzałka napięcia).
        return Circuit.Of(circuit.Parts.Select(part => reversed.Contains(part.Name) ? part with { Plus = part.Minus, Minus = part.Plus } : part), circuit.Output, circuit.Input);
    }

    // Zmienna s jako funkcja wymierna.
    private static RationalFunction S { get; } = RationalFunction.Of(Symbol.S);

    // Czas t.
    private static MathNode T { get; } = new MathNode.Symbol("t");

    // Prąd oczka przez wyjście: rząd pochodnej prądu (ujemny: całka) i współczynnik, i⁽ᵏ⁾ = c·y.
    private static (int Order, RationalFunction Value) Current(PassivePart target, OutputKind kind) => kind == OutputKind.PartCurrent
        // Prąd wyjściowy to prąd oczka.
        ? (0, RationalFunction.One)
        // Napięcie elementu wyjściowego.
        : target switch
        {
            // i = u_R/R.
            ResistorPart => (0, target.Value.Inverse()),
            // i = C·du_C/dt.
            CapacitorPart => (1, target.Value),
            // di/dt = u_L/L, czyli i = (1/L)∫u_L.
            _ => (-1, target.Value.Inverse()),
        };

    // Napięcie elementu przez wyjście: rząd pochodnej wyjścia i współczynnik.
    private static (int Order, RationalFunction Value) Voltage(PassivePart part, int order, RationalFunction value) => part switch
    {
        // u_R = R·i.
        ResistorPart => (order, part.Value * value),
        // u_L = L·di/dt.
        InductorPart => (order + 1, part.Value * value),
        // u_C = (1/C)∫i dt.
        _ => (order - 1, value / part.Value),
    };

    // Prąd z równania elementu wyjściowego: i = u_R/R, i = C·du_C/dt, di/dt = u_L/L albo i = i_R.
    private static MathNode CurrentLaw(PassivePart target, OutputKind kind, MathNode y)
    {
        // Prąd i.
        MathNode i = new MathNode.Symbol("i");
        // Wyjście prądowe.
        if (kind == OutputKind.PartCurrent)
        {
            // i = i_R.
            return MathNode.EquationOf(i, y);
        }

        // Według elementu.
        return target switch
        {
            // i = u_R/R.
            ResistorPart => MathNode.EquationOf(i, new MathNode.Fraction(y, Name(target))),
            // i = C·du_C/dt.
            CapacitorPart => MathNode.EquationOf(i, MathNode.ProductOf(Name(target), Leibniz(y, 1))),
            // di/dt = u_L/L.
            _ => MathNode.EquationOf(Leibniz(i, 1), new MathNode.Fraction(y, Name(target))),
        };
    }

    // Prawo elementu dla m-tej pochodnej jego napięcia: R·dᵐi/dtᵐ, L·dᵐ⁺¹i/dtᵐ⁺¹, (1/C)·dᵐ⁻¹i/dtᵐ⁻¹.
    private static MathNode PartLaw(PassivePart part, int lift)
    {
        // Prąd i.
        MathNode i = new MathNode.Symbol("i");
        // Według elementu.
        return part switch
        {
            // R·i.
            ResistorPart => MathNode.ProductOf(Name(part), Leibniz(i, lift)),
            // L·di/dt.
            InductorPart => MathNode.ProductOf(Name(part), Leibniz(i, lift + 1)),
            // Pochodna napięcia kondensatora: i/C.
            _ when lift > 0 => new MathNode.Fraction(Leibniz(i, lift - 1), Name(part)),
            // Samo napięcie kondensatora: (1/C)∫i dt.
            _ => MathNode.ProductOf(new MathNode.Fraction(new MathNode.Number(BigRational.One), Name(part)), new MathNode.Text("∫"), i, new MathNode.Text("dt")),
        };
    }

    // sᵏ razy wyraz (k = 0: sam wyraz).
    internal static MathNode SPower(int power, MathNode node) => power switch
    {
        // Bez s.
        0 => node,
        // s·wyraz.
        1 => MathNode.ProductOf(new MathNode.Symbol("s"), node),
        // sᵏ·wyraz.
        _ => MathNode.ProductOf(new MathNode.Power(new MathNode.Symbol("s"), new MathNode.Number(power)), node),
    };

    // Pochodna w zapisie d/dt (rząd 0: sam wyraz, ujemny: całka).
    internal static MathNode Leibniz(MathNode node, int order) => order switch
    {
        // Bez pochodnej.
        0 => node,
        // Pochodna.
        > 0 => new MathNode.Derivative(node, order, DerivativeNotation.Leibniz),
        // Całka.
        _ => MathNode.RowOf(new MathNode.Text("∫"), node, new MathNode.Text("dt")),
    };

    // Nazwa funkcji czasu z indeksem: e → e, e1 → e_1 (wzór rysuje indeks na dole).
    internal static string FunctionName(string name) => name.Length > 1 ? $"{name[..1]}_{name[1..].TrimStart('_')}" : name;

    // Napięcie elementu u_nazwa.
    internal static MathNode VoltageOf(PassivePart part) => new MathNode.Symbol("u", part.Name);

    // Nazwa elementu jako symbol.
    private static MathNode Name(PassivePart part) => Symbol.TryCreate(part.Name, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(part.Name);

    // Jak Times, ale 1/(RC)·u_R zapisane jako u_R/(RC) (jak w zeszycie).
    internal static MathNode Over(RationalFunction value, MathNode node) => value.Numerator == Polynomial.One && value.Denominator != Polynomial.One
        // Wyraz nad mianownikiem.
        ? new MathNode.Fraction(node, CircuitTransfer.PolynomialNode(value.Denominator))
        // Zwykły iloczyn.
        : Times(value, node);

    // Współczynnik razy wyraz: 1 bez liczby, ułamek L/R jako ułamek (licznik nad mianownikiem).
    internal static MathNode Times(RationalFunction value, MathNode node)
    {
        // Jedynka.
        if (value == RationalFunction.One)
        {
            // Sam wyraz.
            return node;
        }

        // Współczynnik jak w zeszycie.
        MathNode coefficient = Coefficient(value);
        // Suma w nawiasie, reszta bez.
        return MathNode.ProductOf(coefficient is MathNode.Sum ? new MathNode.Group(coefficient) : coefficient, node);
    }

    // Współczynnik: wyrażenie w R, L, C i s jako ułamek licznik/mianownik (L/R, 1/(RC), s²·L/R).
    private static MathNode Coefficient(RationalFunction value)
    {
        // Licznik.
        MathNode numerator = CircuitTransfer.PolynomialNode(value.Numerator);
        // Mianownik 1: sam licznik.
        return value.Denominator == Polynomial.One ? numerator : new MathNode.Fraction(numerator, CircuitTransfer.PolynomialNode(value.Denominator));
    }

    // Wielomian w s o współczynnikach z ułamkami (L/R·s² + s + 1/(RC)), od najwyższej potęgi.
    internal static MathNode SPolynomial(RationalFunction polynomial)
    {
        // Wspólny mianownik współczynników.
        Polynomial common = polynomial.Denominator;
        // Współczynniki licznika przy potęgach s od najwyższej.
        IReadOnlyList<Polynomial> coefficients = polynomial.Numerator.CoefficientsIn(Symbol.S);
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każda potęga.
        for (int index = 0; index < coefficients.Count; index++)
        {
            // Potęga.
            int power = coefficients.Count - 1 - index;
            // Współczynnik jako funkcja wymierna (skrócony).
            RationalFunction value = RationalFunction.FromPolynomial(coefficients[index]) / RationalFunction.FromPolynomial(common);
            // Zero pomijamy.
            if (value.IsZero)
            {
                // Dalej.
                continue;
            }

            // s^potęga.
            MathNode? sPower = power switch { 0 => null, 1 => new MathNode.Symbol("s"), _ => new MathNode.Power(new MathNode.Symbol("s"), new MathNode.Number(power)) };
            // Wyraz: sam współczynnik, samo s albo iloczyn.
            terms.Add(new MathNode.SumTerm(false, sPower is null ? Coefficient(value) : Times(value, sPower)));
        }

        // Jeden wyraz bez sumy.
        return terms is [var single] ? single.Node : MathNode.SumOf(terms);
    }

    /// <summary>The loop: source, output, output part, parts in order, voltages as c·y⁽ᵏ⁾, derivatives of the law and G(s).</summary>
    // Model oczka.
    internal sealed record LoopModel(CircuitPart Source, CircuitOutput Output, PassivePart Target, ImmutableArray<PassivePart> Parts,
        ImmutableArray<(PassivePart Part, int Order, RationalFunction Value)> Terms, int Shift, RationalFunction Denominator, RationalFunction Transfer);
}
