// Biblioteki: kultura liczb, algebra, wzory i rozwiązania.
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The operator transfer function G(s) = Y(s)/E(s) of a circuit, step by step (ELE-004, docs/MATH.md §13.2): the operator
/// circuit, then the voltage (current) divider for a series-parallel circuit or the node potentials with Cramer's rule for
/// the others, the result with a positive leading coefficient of the denominator and a check by the second method.
/// </summary>
// Transmitancja operatorowa obwodu krok po kroku.
public static class CircuitTransfer
{
    /// <summary>The largest number of unknowns of the node equations shown step by step.</summary>
    // Najwięcej niewiadomych w równaniach węzłowych.
    public const int MaxUnknowns = 8;

    /// <summary>The transfer function by the node potentials (the reference method).</summary>
    // Transmitancja metodą potencjałów węzłowych.
    public static RationalFunction Compute(Circuit circuit)
    {
        // Obwód musi być poprawny.
        Check(circuit);
        // Układ z eliminacją źródeł uziemionych.
        CircuitNodalSystem system = CircuitNodalSystem.Build(circuit);
        // Wyjście; prąd źródła wyeliminowanego z pełnego układu.
        return system.Output(circuit.Output!) ?? CircuitNodalSystem.Build(circuit, eliminate: false).Output(circuit.Output!)!;
    }

    /// <summary>The transfer function by the divider of a series-parallel circuit; null when the divider does not apply.</summary>
    // Transmitancja z dzielnika (null, gdy obwód nie jest szeregowo-równoległy).
    public static RationalFunction? ByDivider(Circuit circuit) => Divider(circuit) is { } divider ? divider.Value : null;

    /// <summary>The solution „Transmitancja operatorowa” of a correct circuit.</summary>
    // Rozwiązanie krok po kroku.
    public static Solution Explain(Circuit circuit)
    {
        // Obwód musi być poprawny.
        Check(circuit);
        // Wejście i wyjście.
        CircuitPart input = circuit.InputSource!;
        // Wyjście.
        CircuitOutput output = circuit.Output!;
        // Kroki.
        List<SolutionStep> steps = [OperatorStep(circuit, input)];
        // Wynik metodą węzłową (zawsze, do sprawdzenia).
        RationalFunction nodal = Compute(circuit);
        // Dzielnik, gdy się da.
        DividerPath? divider = Divider(circuit);
        // Metody sprawdzające.
        List<string> verified = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Wynik metody głównej.
        RationalFunction transfer;
        // Obwód szeregowo-równoległy: dzielnik, sprawdzenie węzłami.
        if (divider is not null)
        {
            // Kroki dzielnika.
            steps.AddRange(DividerSteps(circuit, input, output, divider, steps.Count));
            // Wynik.
            transfer = divider.Value;
            // Sprawdzenie.
            steps.Add(CheckStep(steps.Count + 1, "metoda potencjałów węzłowych", nodal, transfer));
            // Zgodność.
            Note(transfer == nodal, "metoda potencjałów węzłowych", verified, warnings);
        }
        // Inny obwód: węzły, sprawdzenie pełną metodą węzłową z prądami źródeł.
        else
        {
            // Układ.
            CircuitNodalSystem system = CircuitNodalSystem.Build(circuit);
            // Za dużo niewiadomych na rozwiązanie krok po kroku.
            if (system.Size > MaxUnknowns)
            {
                // Polski komunikat.
                throw new ArgumentException($"Równania węzłowe mają {system.Size} niewiadomych, a rozwiązanie krok po kroku obsługuje najwyżej {MaxUnknowns}. Uprość obwód.", nameof(circuit));
            }

            // Kroki metody węzłowej.
            steps.AddRange(NodalSteps(circuit, input, output, system, steps.Count));
            // Wynik.
            transfer = nodal;
            // Pełna metoda węzłowa: wszystkie potencjały i prądy źródeł napięcia jako niewiadome.
            RationalFunction full = CircuitNodalSystem.Build(circuit, eliminate: false).Output(output)!;
            // Sprawdzenie.
            steps.Add(CheckStep(steps.Count + 1, "pełna metoda węzłowa z prądami źródeł napięcia", full, transfer));
            // Zgodność.
            Note(transfer == full, "pełna metoda węzłowa z prądami źródeł napięcia", verified, warnings);
        }

        // Wynik w ramce.
        MathNode result = MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), Display(transfer));
        // Rozwiązanie.
        return new Solution($"Transmitancja operatorowa G(s) = {OutputName(output)}(s)/{InputName(input)}(s)", divider is not null ? "Dzielnik napięcia" : "Metoda potencjałów węzłowych", steps, result, warnings, verified);
    }

    /// <summary>A transfer function in the form of the classes: no nested fractions, the denominator in descending powers of s with a positive leading coefficient.</summary>
    // Postać wyniku: mianownik z dodatnim współczynnikiem przy najwyższej potędze s.
    public static MathNode Display(RationalFunction transfer)
    {
        // Wynik musi być podany.
        ArgumentNullException.ThrowIfNull(transfer);
        // Licznik.
        Polynomial numerator = transfer.Numerator;
        // Mianownik.
        Polynomial denominator = transfer.Denominator;
        // Współczynnik przy najwyższej potędze s.
        Polynomial leading = denominator.CoefficientsIn(Symbol.S)[0];
        // Ujemny: zmieniamy znak licznika i mianownika.
        if (leading.Terms[0].Coefficient.Sign < 0)
        {
            // Licznik.
            numerator = -numerator;
            // Mianownik.
            denominator = -denominator;
        }

        // Mianownik 1: sam licznik.
        if (denominator == Polynomial.One)
        {
            // Wielomian.
            return PolynomialNode(numerator);
        }

        // Cały licznik ujemny: minus przed ułamkiem.
        bool negative = numerator.Terms.All(term => term.Coefficient.Sign < 0);
        // Ułamek.
        MathNode fraction = new MathNode.Fraction(PolynomialNode(negative ? -numerator : numerator), PolynomialNode(denominator));
        // Ze znakiem.
        return negative ? MathNode.Negate(fraction) : fraction;
    }

    /// <summary>A polynomial as in the classes: descending powers of s, in every term R before L before C (RCs, LCs², Ls + R).</summary>
    // Wielomian jak na zajęciach: malejące potęgi s, w wyrazie najpierw R, potem L, potem C.
    public static MathNode PolynomialNode(Polynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Zero.
        if (polynomial.IsZero)
        {
            // Liczba 0.
            return new MathNode.Number(BigRational.Zero);
        }

        // Współczynniki przy potęgach s od najwyższej.
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każda potęga.
        for (int i = 0; i < coefficients.Count; i++)
        {
            // Potęga s.
            int power = coefficients.Count - 1 - i;
            // Współczynnik.
            Polynomial coefficient = coefficients[i];
            // Zerowy pomijamy.
            if (coefficient.IsZero)
            {
                // Dalej.
                continue;
            }

            // Wyraz wolny albo współczynnik z jednym wyrazem: osobne wyrazy.
            if (power == 0 || coefficient.Terms.Count == 1)
            {
                // Każdy wyraz współczynnika razy s^potęga.
                terms.AddRange(coefficient.Terms.Select(term => new MathNode.SumTerm(term.Coefficient.Sign < 0, TermNode(term.Coefficient.Abs(), term.Monomial, power))));
            }
            // Współczynnik złożony: nawias razy s^potęga.
            else
            {
                // Minus wyciągnięty, gdy pierwszy wyraz jest ujemny.
                bool negative = coefficient.Terms[0].Coefficient.Sign < 0;
                // Nawias.
                MathNode group = new MathNode.Group(PolynomialNode(negative ? -coefficient : coefficient));
                // Wyraz.
                terms.Add(new MathNode.SumTerm(negative, MathNode.ProductOf(group, SPower(power))));
            }
        }

        // Jeden dodatni wyraz to sam węzeł.
        return terms is [{ Negative: false } single] ? single.Node : new MathNode.Sum(new ValueList<MathNode.SumTerm>(terms));
    }

    // Wyraz: liczba (bez 1), symbole w kolejności R, L, C, inne, potem s^potęga.
    private static MathNode TermNode(BigRational magnitude, Monomial monomial, int power)
    {
        // Czynniki.
        List<MathNode> factors = [];
        // Liczba różna od 1 albo wyraz bez symboli.
        if (magnitude != BigRational.One || (monomial.IsOne && power == 0))
        {
            // Liczba.
            factors.Add(new MathNode.Number(magnitude));
        }

        // Symbole w kolejności zajęć.
        foreach ((Symbol symbol, int exponent) in monomial.Factors.OrderBy(factor => Rank(factor.Symbol.Name)).ThenBy(factor => factor.Symbol.Name, StringComparer.Ordinal))
        {
            // Symbol z potęgą.
            MathNode node = MathNode.FromSymbol(symbol);
            // Wykładnik większy od 1.
            factors.Add(exponent == 1 ? node : new MathNode.Power(node, new MathNode.Number(exponent)));
        }

        // Potęga s.
        if (power > 0)
        {
            // s^potęga.
            factors.Add(SPower(power));
        }

        // Jeden czynnik albo iloczyn.
        return factors.Count == 1 ? factors[0] : MathNode.ProductOf(factors);
    }

    // Kolejność liter: R, L, C, reszta.
    private static int Rank(string name) => name[0] switch { 'R' => 0, 'L' => 1, 'C' => 2, _ => 3 };

    // s albo s^k.
    private static MathNode SPower(int power) => power == 1 ? new MathNode.Symbol("s") : new MathNode.Power(new MathNode.Symbol("s"), new MathNode.Number(power));

    /// <summary>The symbol of the input transform: E(s) for a voltage source e, J for a current source j (with the rest of the name as a subscript).</summary>
    // Nazwa transformaty wejścia: E albo J.
    public static string InputName(CircuitPart input)
    {
        // Źródło musi być podane.
        ArgumentNullException.ThrowIfNull(input);
        // Litera rodzaju.
        string letter = input is CurrentSourcePart ? "J" : "E";
        // Reszta nazwy jako indeks.
        return input.Name.Length > 1 ? $"{letter}_{input.Name[1..]}" : letter;
    }

    /// <summary>The symbol of the output transform: U_C, I_L or U_12.</summary>
    // Nazwa transformaty wyjścia.
    public static string OutputName(CircuitOutput output)
    {
        // Wyjście musi być podane.
        ArgumentNullException.ThrowIfNull(output);
        // Według rodzaju.
        return output.Kind switch
        {
            // Napięcie elementu.
            OutputKind.PartVoltage => $"U_{output.Part}",
            // Prąd elementu.
            OutputKind.PartCurrent => $"I_{output.Part}",
            // Napięcie między węzłami.
            _ => string.Create(CultureInfo.InvariantCulture, $"U_{output.Plus}{output.Minus}"),
        };
    }

    // Sprawdza poprawność obwodu; błędy po polsku w wyjątku.
    private static void Check(Circuit circuit)
    {
        // Obwód musi być podany.
        ArgumentNullException.ThrowIfNull(circuit);
        // Błędy.
        if (circuit.Validate() is { IsEmpty: false } errors)
        {
            // Wszystkie naraz.
            throw new ArgumentException(string.Join(" ", errors), nameof(circuit));
        }
    }

    // Krok 1: obwód operatorowy.
    private static SolutionStep OperatorStep(Circuit circuit, CircuitPart input)
    {
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Transmitancję liczymy przy zerowych warunkach początkowych (napięcia kondensatorów i prądy cewek równe 0 w chwili 0⁻). ")
            .AddText($"Każdy element zastępujemy impedancją operatorową: Z = R, Z = sL, Z = 1/(sC), a źródło transformatą {InputName(input)}(s). ")
            .AddText(circuit.Sources.Length > 1 ? "Pozostałe źródła nie są wejściem: źródło napięcia zastępujemy zwarciem, źródło prądu przerwą (zasada superpozycji)." : string.Empty)
            .Build();
        // Impedancje elementów.
        MathNode[] impedances = [.. circuit.Parts.OfType<PassivePart>().Select(part => MathNode.EquationOf(Z(part.Name), KindFormula(part), Display(part.Impedance)))];
        // Krok.
        return new SolutionStep(1, "Obwód operatorowy", "circuit.transfer.operator", body, impedances, new CircuitSnapshot(circuit, Operator: true));
    }

    // Wzór ogólny impedancji elementu (R, sL, 1/(sC)) z nazwą elementu.
    private static MathNode KindFormula(PassivePart part) => part switch
    {
        // Rezystor.
        ResistorPart => Name(part.Name),
        // Cewka.
        InductorPart => MathNode.ProductOf(new MathNode.Symbol("s"), Name(part.Name)),
        // Kondensator.
        _ => new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(new MathNode.Symbol("s"), Name(part.Name))),
    };

    // Kroki dzielnika napięcia.
    private static IEnumerable<SolutionStep> DividerSteps(Circuit circuit, CircuitPart input, CircuitOutput output, DividerPath divider, int done)
    {
        // Numer kroku.
        int number = done;
        // Impedancje zastępcze połączeń równoległych.
        if (divider.Names.Count > 0)
        {
            // Opis.
            RichText body = new RichTextBuilder().AddText("Połączenia szeregowe dodajemy: Z = Z₁ + Z₂. Połączenie równoległe zastępujemy jedną impedancją: Z = Z₁Z₂/(Z₁ + Z₂), a dla więcej gałęzi 1/Z = 1/Z₁ + 1/Z₂ + …").Build();
            // Każda impedancja zastępcza.
            MathNode[] formulas = [.. divider.Names.Select(pair => MathNode.EquationOf(Z(pair.Value), Expression(pair.Key, divider.Names, top: true), Display(pair.Key.Impedance)))];
            // Krok.
            yield return new SolutionStep(++number, "Impedancje zastępcze", "circuit.transfer.equivalent", body, formulas, new CircuitSnapshot(circuit, Operator: true, string.Join(",", divider.Names.Keys.SelectMany(tree => tree.Parts()).Select(part => part.Name).Distinct())));
        }

        // Wyjście i wejście.
        MathNode y = Label(OutputName(output));
        // Wejście.
        MathNode e = Label(InputName(input));
        // Opis dzielnika.
        RichTextBuilder text = new RichTextBuilder()
            .AddText(input is CurrentSourcePart
                ? "Prąd źródła płynie przez impedancję zastępczą całego obwodu, więc napięcie na niej to J(s)·Z. "
                : "Napięcie źródła rozkłada się na połączenie szeregowe w stosunku impedancji: na części Zₖ przypada U·Zₖ/(Z₁ + Z₂ + …). ")
            .AddText("Połączenie równoległe ma na każdej gałęzi to samo napięcie.");
        // Prąd na wyjściu.
        if (output.Kind == OutputKind.PartCurrent)
        {
            // Prawo Ohma.
            text.AddText($" Prąd elementu z prawa Ohma: I = U/Z_{output.Part}.");
        }

        // Ogólnie (impedancje) i po podstawieniu.
        MathNode general = MathNode.ProductOf([e, .. divider.Factors.Select(factor => factor.Formula)]);
        // Po podstawieniu wartości.
        MathNode substituted = MathNode.ProductOf([e, .. divider.Factors.Select(factor => Grouped(Display(factor.Value)))]);
        // Znak minus, gdy strzałka wyjścia jest przeciwna.
        MathNode Signed(MathNode node) => divider.Negative ? MathNode.Negate(node) : node;
        // Wzór.
        MathNode chain = MathNode.EquationOf(y, Signed(general), Signed(substituted));
        // Transmitancja.
        MathNode transfer = MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), new MathNode.Fraction(y, e), Display(divider.Value));
        // Krok.
        yield return new SolutionStep(++number, input is CurrentSourcePart ? "Dzielnik prądu i prawo Ohma" : "Dzielnik napięcia", "circuit.transfer.divider", text.Build(), [chain, transfer], new CircuitSnapshot(circuit, Operator: true, output.Part ?? string.Empty));
    }

    // Kroki metody potencjałów węzłowych.
    private static IEnumerable<SolutionStep> NodalSteps(Circuit circuit, CircuitPart input, CircuitOutput output, CircuitNodalSystem system, int done)
    {
        // Numer kroku.
        int number = done;
        // Wejście.
        MathNode e = Label(InputName(input));
        // Potencjały znane.
        MathNode[] known = [.. system.Fixed.Select(pair => MathNode.EquationOf(Potential(pair.Key), Scaled(pair.Value, e)))];
        // Opis.
        RichText nodes = new RichTextBuilder()
            .AddText("Węzeł 0 to masa (potencjał 0). Źródło napięcia połączone z masą wyznacza potencjał swojego plusa. ")
            .AddText(system.UnknownCurrents.IsEmpty ? string.Empty : "Prąd źródła napięcia, które nie jest połączone z masą, jest dodatkową niewiadomą, a jego napięcie dodatkowym równaniem. ")
            .AddText($"Niewiadome: {string.Join(", ", system.UnknownNodes.Select(node => string.Create(CultureInfo.InvariantCulture, $"V{Sub(node)}")).Concat(system.UnknownCurrents.Select(source => $"I_{source.Name}")))}.")
            .Build();
        // Krok potencjałów.
        yield return new SolutionStep(++number, "Węzły i potencjały", "circuit.transfer.nodes", nodes, known, new CircuitSnapshot(circuit, Operator: true));
        // Równania prądowe.
        List<MathNode> kcl = [];
        // Każdy węzeł o nieznanym potencjale.
        foreach (int node in system.UnknownNodes)
        {
            // Wyrazy: prądy wypływające przez elementy bierne.
            List<string> terms = [.. circuit.Parts.OfType<PassivePart>().Where(part => part.Touches(node)).Select(part => string.Create(CultureInfo.InvariantCulture, $"(V{Sub(node)} − V{Sub(part.Plus == node ? part.Minus : part.Plus)})/Z_{part.Name}"))];
            // Źródła prądu i prądy źródeł napięcia.
            foreach (CircuitPart part in circuit.Parts.Where(part => part is CurrentSourcePart || (part is VoltageSourcePart voltage && system.UnknownCurrents.Contains(voltage))).Where(part => part.Touches(node)))
            {
                // Prąd wpływa do plusa: w sumie wypływających ze znakiem minus.
                terms.Add($"{(part.Plus == node ? "− " : string.Empty)}{(part is CurrentSourcePart ? Current(part, input) : $"I_{part.Name}")}");
            }

            // Równanie węzła.
            kcl.Add(new MathNode.Text(string.Create(CultureInfo.InvariantCulture, $"węzeł {node}: {string.Join(" + ", terms).Replace("+ −", "−", StringComparison.Ordinal)} = 0")));
        }

        // Równania źródeł napięcia z niewiadomym prądem.
        foreach (VoltageSourcePart source in system.UnknownCurrents)
        {
            // Napięcie źródła.
            kcl.Add(new MathNode.Text(string.Create(CultureInfo.InvariantCulture, $"źródło {source.Name}: V{Sub(source.Plus)} − V{Sub(source.Minus)} = {(source.Name == input.Name ? InputName(input) : "0")}")));
        }

        // Opis.
        RichText law = new RichTextBuilder().AddText("W każdym węźle o nieznanym potencjale suma prądów wypływających jest równa zeru (prawo prądowe Kirchhoffa); prąd elementu to różnica potencjałów przez impedancję.").Build();
        // Krok równań.
        yield return new SolutionStep(++number, "Prawo prądowe Kirchhoffa w węzłach", "circuit.transfer.kcl", law, kcl);
        // Kolumna niewiadomych.
        MathNode unknowns = Column([.. system.UnknownNodes.Select(Potential), .. system.UnknownCurrents.Select(source => (MathNode)new MathNode.Symbol("I", source.Name))]);
        // Prawa strona jako wektor razy wejście.
        MathNode right = MathNode.ProductOf(Column([.. system.Right.Select(DisplayBuilder.FromRational)]), e);
        // Opis.
        RichText matrix = new RichTextBuilder().AddText("Zbieramy współczynniki: na przekątnej suma admitancji przy węźle, poza nią minus admitancja między węzłami; znane potencjały i źródła przechodzą na prawą stronę.").Build();
        // Krok macierzy.
        yield return new SolutionStep(++number, "Układ równań węzłowych", "circuit.transfer.matrix", matrix, [MathNode.EquationOf(MathNode.ProductOf(Matrix(system.Matrix), unknowns), right)]);
        // Niewiadome potrzebne na wyjściu.
        int[] needed = [.. Needed(circuit, output).Select(node => system.UnknownNodes.IndexOf(node)).Where(index => index >= 0).Distinct().Order()];
        // Wzory Cramera.
        List<MathNode> cramer = [MathNode.EquationOf(new MathNode.Text("det Y"), Display(system.Determinant))];
        // Każda potrzebna niewiadoma.
        foreach (int index in needed)
        {
            // Wyznacznik z kolumną zastąpioną.
            RationalFunction replaced = system.Replaced(index).Determinant();
            // Nazwa niewiadomej.
            MathNode name = Potential(system.UnknownNodes[index]);
            // Wzór.
            cramer.Add(MathNode.EquationOf(new MathNode.Fraction(name, e), new MathNode.Fraction(new MathNode.Text($"det Y{Sub(index + 1)}"), new MathNode.Text("det Y")), Display(system.Solution[index])));
            // Wyznacznik licznika osobno.
            cramer.Insert(cramer.Count - 1, MathNode.EquationOf(new MathNode.Text($"det Y{Sub(index + 1)}"), Display(replaced)));
        }

        // Wyjście z potencjałów.
        RationalFunction value = Compute(circuit);
        // Wzór wyjścia.
        cramer.Add(MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), new MathNode.Fraction(Label(OutputName(output)), e), OutputFormula(circuit, output), Display(value)));
        // Opis.
        RichText rule = new RichTextBuilder().AddText("Wzór Cramera: niewiadoma to iloraz wyznacznika macierzy z jej kolumną zastąpioną prawą stroną i wyznacznika macierzy. Wyjście wyrażamy przez potencjały.").Build();
        // Krok Cramera.
        yield return new SolutionStep(++number, "Wzór Cramera i wyjście", "circuit.transfer.cramer", rule, cramer, new CircuitSnapshot(circuit, Operator: true, output.Part ?? string.Empty));
    }

    // Krok sprawdzenia drugą metodą.
    private static SolutionStep CheckStep(int number, string method, RationalFunction other, RationalFunction transfer)
    {
        // Zgodność.
        bool same = other == transfer;
        // Opis.
        RichText body = new RichTextBuilder().AddText($"Tę samą transmitancję liczymy drugą metodą ({method}) i porównujemy.").Build();
        // Krok.
        return new SolutionStep(number, "Sprawdzenie drugą metodą", "circuit.transfer.check", body, [MathNode.EquationOf(new MathNode.Function("G", new MathNode.Symbol("s")), Display(other))], kind: StepKind.Check, verdict: same ? "Wyniki obu metod są równe." : "Wyniki metod się różnią: to błąd programu, zgłoś go razem z obwodem.");
    }

    // Zapisuje zgodność metod.
    private static void Note(bool same, string method, List<string> verified, List<string> warnings)
    {
        // Zgodne.
        if (same)
        {
            // Metoda sprawdzająca.
            verified.Add(method);
        }
        // Różne.
        else
        {
            // Ostrzeżenie.
            warnings.Add($"Wynik różni się od wyniku metody: {method}. To błąd programu: zgłoś go razem z obwodem.");
        }
    }

    // Węzły, których potencjały są potrzebne na wyjściu.
    private static IEnumerable<int> Needed(Circuit circuit, CircuitOutput output) =>
        output.Kind == OutputKind.NodeVoltage ? [output.Plus, output.Minus] : circuit.Find(output.Part!) is { } part ? [part.Plus, part.Minus] : [];

    // Wzór wyjścia przez potencjały.
    private static MathNode OutputFormula(Circuit circuit, CircuitOutput output)
    {
        // Węzły.
        int[] nodes = [.. Needed(circuit, output)];
        // Różnica potencjałów (bez zera masy).
        MathNode difference = nodes[1] == Circuit.Ground ? Potential(nodes[0]) : nodes[0] == Circuit.Ground ? MathNode.Negate(Potential(nodes[1])) : MathNode.SumOf(MathNode.Plus(Potential(nodes[0])), MathNode.Minus(Potential(nodes[1])));
        // Wejście.
        MathNode e = Label(InputName(circuit.InputSource!));
        // Prąd elementu biernego: przez impedancję.
        if (output.Kind == OutputKind.PartCurrent && circuit.Find(output.Part!) is PassivePart part)
        {
            // Ułamek.
            return new MathNode.Fraction(Grouped(difference), MathNode.ProductOf(Z(part.Name), e));
        }

        // Napięcie: różnica przez wejście.
        return new MathNode.Fraction(difference, e);
    }

    // Dzielnik: droga od korzenia drzewa do elementu wyjścia.
    private static DividerPath? Divider(Circuit circuit)
    {
        // Obwód musi być poprawny (inaczej brak dzielnika).
        if (!circuit.Validate().IsEmpty || circuit.Output is not { Kind: not OutputKind.NodeVoltage, Part: { } name } output)
        {
            // Brak.
            return null;
        }

        // Element wyjścia musi być bierny.
        if (circuit.Find(name) is not PassivePart || SeriesParallelReduction.Reduce(circuit) is not { } root)
        {
            // Brak.
            return null;
        }

        // Nazwy połączeń równoległych: Z_z1, Z_z2… w kolejności przejścia drzewa.
        Dictionary<ImpedanceTree, string> names = new(ReferenceEqualityComparer.Instance);
        // Nadajemy nazwy.
        NameParallels(root, names);
        // Czynniki.
        List<Factor> factors = [];
        // Źródło prądu: napięcie na całym dwójniku to J·Z.
        if (circuit.InputSource is CurrentSourcePart)
        {
            // Czynnik Z całego dwójnika.
            factors.Add(new Factor(Expression(root, names, top: false), root.Impedance));
        }

        // Węzeł bieżący.
        ImpedanceTree node = root;
        // Schodzimy do liścia wyjścia.
        while (node is not ImpedanceTree.Leaf)
        {
            // Gałąź z elementem wyjścia.
            ImpedanceTree child = node switch
            {
                // Szereg: element zawierający wyjście.
                ImpedanceTree.Series series => series.Items.First(item => item.Parts().Any(part => part.Name == name)),
                // Równoległe: gałąź z wyjściem.
                ImpedanceTree.Parallel parallel => parallel.Items.First(item => item.Parts().Any(part => part.Name == name)),
                // Inaczej nie ma.
                _ => throw new InvalidOperationException("Nieznany węzeł drzewa."),
            };
            // Szereg dzieli napięcie.
            if (node is ImpedanceTree.Series)
            {
                // Czynnik Zₖ/(Z₁ + Z₂ + …).
                factors.Add(new Factor(new MathNode.Fraction(Expression(child, names, top: false), Expression(node, names, top: true)), child.Impedance / node.Impedance));
            }

            // Niżej.
            node = child;
        }

        // Liść wyjścia.
        ImpedanceTree.Leaf leaf = (ImpedanceTree.Leaf)node;
        // Prąd: przez impedancję elementu.
        if (output.Kind == OutputKind.PartCurrent)
        {
            // Czynnik 1/Z.
            factors.Add(new Factor(new MathNode.Fraction(new MathNode.Number(BigRational.One), Z(name)), leaf.Impedance.Inverse()));
        }

        // Wartość: iloczyn czynników ze znakiem.
        RationalFunction value = factors.Aggregate(RationalFunction.One, (product, factor) => product * factor.Value);
        // Strzałka przeciwna.
        bool negative = leaf.Reversed;
        // Droga dzielnika.
        return new DividerPath(factors, names, negative, negative ? -value : value);
    }

    // Nadaje nazwy połączeniom równoległym (od najgłębszych).
    private static void NameParallels(ImpedanceTree tree, Dictionary<ImpedanceTree, string> names)
    {
        // Gałęzie.
        IEnumerable<ImpedanceTree> items = tree switch
        {
            // Szereg.
            ImpedanceTree.Series series => series.Items,
            // Równoległe.
            ImpedanceTree.Parallel parallel => parallel.Items,
            // Liść.
            _ => [],
        };
        // Najpierw wnętrze (nazwy od środka).
        foreach (ImpedanceTree item in items)
        {
            // Rekurencja.
            NameParallels(item, names);
        }

        // Połączenie równoległe dostaje nazwę (także w korzeniu przy źródle prądu, gdzie jest czynnikiem).
        if (tree is ImpedanceTree.Parallel)
        {
            // Kolejna nazwa.
            names[tree] = string.Create(CultureInfo.InvariantCulture, $"z{names.Count + 1}");
        }
    }

    // Wzór impedancji w nazwach elementów; nazwane połączenia równoległe jako Z_zk (poza samym wnętrzem przy top).
    private static MathNode Expression(ImpedanceTree tree, Dictionary<ImpedanceTree, string> names, bool top)
    {
        // Nazwane i nie rozwijamy.
        if (!top && names.TryGetValue(tree, out string? name))
        {
            // Symbol.
            return Z(name);
        }

        // Według rodzaju.
        return tree switch
        {
            // Element.
            ImpedanceTree.Leaf leaf => Z(leaf.Part.Name),
            // Szereg: suma.
            ImpedanceTree.Series series => MathNode.SumOf(series.Items.Select(item => MathNode.Plus(Expression(item, names, top: false)))),
            // Dwie gałęzie równoległe: Z₁Z₂/(Z₁ + Z₂).
            ImpedanceTree.Parallel { Items.Length: 2 } pair => new MathNode.Fraction(
                MathNode.ProductOf(pair.Items.Select(item => Grouped(Expression(item, names, top: false)))),
                MathNode.SumOf(pair.Items.Select(item => MathNode.Plus(Expression(item, names, top: false))))),
            // Więcej gałęzi: 1/(1/Z₁ + 1/Z₂ + …).
            ImpedanceTree.Parallel parallel => new MathNode.Fraction(
                new MathNode.Number(BigRational.One),
                MathNode.SumOf(parallel.Items.Select(item => MathNode.Plus(new MathNode.Fraction(new MathNode.Number(BigRational.One), Expression(item, names, top: false)))))),
            // Inaczej nie ma.
            _ => throw new InvalidOperationException("Nieznany węzeł drzewa."),
        };
    }

    // Suma w nawiasie (w iloczynie).
    private static MathNode Grouped(MathNode node) => node is MathNode.Sum or MathNode.Fraction ? new MathNode.Group(node) : node;

    // Wartość razy wejście: 0, E, −E albo k·E.
    private static MathNode Scaled(RationalFunction value, MathNode e) =>
        value.IsZero ? new MathNode.Number(BigRational.Zero) : value == RationalFunction.One ? e : value == -RationalFunction.One ? MathNode.Negate(e) : MathNode.ProductOf(Grouped(Display(value)), e);

    // Prąd źródła prądu w równaniu: J dla wejścia, 0 dla pozostałych.
    private static string Current(CircuitPart part, CircuitPart input) => part.Name == input.Name ? InputName(input) : "0";

    // Symbol impedancji Z_nazwa.
    private static MathNode.Symbol Z(string name) => new("Z", name);

    // Nazwa elementu jako symbol (litera i reszta w indeksie).
    private static MathNode Name(string name) => Symbol.TryCreate(name, out Symbol? symbol, out _) ? MathNode.FromSymbol(symbol) : new MathNode.Text(name);

    // Napis „U_C” jako symbol z indeksem.
    private static MathNode.Symbol Label(string text) => text.Split('_', 2) is [string letter, string index] ? new(letter, index) : new(text);

    // Potencjał węzła V_n.
    private static MathNode.Symbol Potential(int node) => new("V", node.ToString(CultureInfo.InvariantCulture));

    // Cyfry w indeksie dolnym.
    private static string Sub(int number) => string.Concat(number.ToString(CultureInfo.InvariantCulture).Select(digit => (char)('₀' + (digit - '0'))));

    // Kolumna wzorów.
    private static MathNode Column(IEnumerable<MathNode> items) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(items.Select(item => new ValueList<MathNode>([item]))));

    // Macierz wzorów.
    private static MathNode Matrix(RationalMatrix matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(Enumerable.Range(0, matrix.RowCount).Select(row => new ValueList<MathNode>(Enumerable.Range(0, matrix.ColumnCount).Select(column => Display(matrix[row, column]))))));

    // Czynnik dzielnika: wzór w impedancjach i wartość.
    private sealed record Factor(MathNode Formula, RationalFunction Value);

    // Droga dzielnika: czynniki, nazwy połączeń równoległych, znak i wynik.
    private sealed record DividerPath(List<Factor> Factors, Dictionary<ImpedanceTree, string> Names, bool Negative, RationalFunction Value);
}
