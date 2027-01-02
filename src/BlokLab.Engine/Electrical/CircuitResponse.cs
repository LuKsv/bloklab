// Biblioteki: kolekcje niezmienne, algebra, wzory, równania, funkcje czasu, obliczenia przybliżone i rozwiązania.
using System.Collections.Immutable;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The response of a circuit to the given input e(t) (ELE-006, docs/MATH.md §13.4): the input-output equation of
/// <see cref="CircuitEquation"/>, the values y⁽ᵏ⁾(0⁺) from the zero state (u_C(0⁻) = 0, i_L(0⁻) = 0) by the initial value
/// theorem, the operator method of <see cref="OdeSolver"/>, the voltages of the other parts (from Kirchhoff's voltage law in a
/// single loop) and the checks: substitution into the equation, the initial values and a simulation for numeric values.
/// </summary>
// Odpowiedź obwodu na zadane wymuszenie.
public sealed class CircuitResponse
{
    // Konstruktor prywatny: odpowiedź powstaje w Solve.
    private CircuitResponse(Solution solution, TimeExpr output, ImmutableSortedDictionary<string, TimeExpr> voltages)
    {
        // Rozwiązanie.
        Solution = solution;
        // Wyjście.
        Output = output;
        // Napięcia pozostałych elementów.
        Voltages = voltages;
    }

    /// <summary>The solution step by step.</summary>
    // Rozwiązanie krok po kroku.
    public Solution Solution { get; }

    /// <summary>The output as a function of time.</summary>
    // Wyjście jako funkcja czasu.
    public TimeExpr Output { get; }

    /// <summary>The voltages of the other passive parts, by name.</summary>
    // Napięcia pozostałych elementów biernych.
    public ImmutableSortedDictionary<string, TimeExpr> Voltages { get; }

    /// <summary>The response of the task's circuit to its input; Polish message in the exception when it cannot be found.</summary>
    // Odpowiedź obwodu z zadania.
    public static CircuitResponse Solve(CircuitTask task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Wymuszenie.
        TimeExpr forcing = task.Forcing ?? throw new ArgumentException("Zadanie nie ma wymuszenia. Dopisz na przykład „e(t) = 5”.", nameof(task));
        // Obwód.
        Circuit circuit = task.Circuit;
        // Wyjście.
        Answer answer = Respond(task, circuit, forcing);
        // Kroki.
        List<SolutionStep> steps = [];
        // Nazwa wyjścia.
        MathNode y = LinearOde.SymbolOf(answer.Equation.Unknown);
        // Tok z zajęć dla jednego oczka przy stanie zerowym (ELE-023).
        List<SolutionStep>? loop = answer.Ode is null ? null : CircuitLoopResponse.Steps(task, forcing, answer.Steps, answer.Output);
        // Jest tok z oczka.
        if (loop is not null)
        {
            // Kroki oczka.
            steps.AddRange(loop);
        }
        // Tok ogólny: równanie, warunki i metoda operatorowa.
        else
        {
            // Krok 1: równanie i wymuszenie.
            List<MathNode> first = [answer.Equation.ToMathNode(), MathNode.EquationOf(Of(LinearOde.SymbolOf(answer.Equation.Input)), forcing.ToMathNode())];
            // Równanie z pochodnymi wymuszenia policzonymi.
            if (answer.Ode is { } ode)
            {
                // Dla t > 0.
                first.Add(ode.ToMathNode());
            }

            // Opis.
            RichTextBuilder intro = new RichTextBuilder().AddText("Do równania wejścia-wyjścia obwodu podstawiamy zadane wymuszenie. ");
            // Pochodne wymuszenia.
            if (answer.Equation.InputCoefficients.Length > 1)
            {
                // Opis pochodnych.
                intro.AddText("Pochodne wymuszenia liczymy dla t > 0, więc warunki początkowe bierzemy w chwili 0⁺.");
            }

            // Krok.
            steps.Add(new SolutionStep(1, "Równanie obwodu i wymuszenie", "circuit.response.equation", intro.Build(), first, new CircuitSnapshot(circuit, Operator: false)));
            // Krok 2: warunki początkowe.
            steps.Add(InitialStep(steps.Count + 1, task, answer, y));
            // Tok metody operatorowej.
            if (answer.Ode is not null)
            {
                // Kroki rozwiązania równania z nowymi numerami.
                steps.AddRange(answer.Steps.Select(step => Renumber(step, steps.Count + 1)));
            }
        }

        // Pozostałe elementy.
        ImmutableSortedDictionary<string, TimeExpr> voltages = Others(task, circuit, forcing, answer, steps);
        // Sprawdzenie podstawieniem i symulacją.
        steps.Add(CheckStep(steps.Count + 1, answer));
        // Szybkość z parametrami: uwaga o skrócie.
        if (answer.Output.Terms.OfType<TimeWave>().Select(wave => wave.Rate).FirstOrDefault(rate => !rate.IsZero && !ParamValue.IsNumber(rate)) is { } rate)
        {
            // Skrót a.
            steps.Add(SolutionBlocks.Notes(steps.Count + 1, [$"Wynik zawiera parametry; dla krótszego zapisu można oznaczyć a = {TextFormatter.Format(CircuitTransfer.Display(-rate))}."]));
        }

        // Metody sprawdzające.
        List<string> verified = ["podstawienie do równania", "warunki początkowe"];
        // Symulacja.
        if (answer.Simulated)
        {
            // Dopisujemy.
            verified.Add("symulacja numeryczna");
        }

        // Wynik w ramce: wyjście w postaci zwiniętej.
        MathNode result = new MathNode.Boxed(MathNode.EquationOf(new MathNode.Function(TextFormatter.Format(y), new MathNode.Symbol("t")), TimeFolding.Of(answer.Output) ?? answer.Output.ToMathNode()));
        // Rozwiązanie.
        Solution solution = new($"Odpowiedź obwodu: {TextFormatter.Format(y)}(t)", "Metoda operatorowa", steps, result, [], verified);
        // Odpowiedź.
        return new CircuitResponse(solution, answer.Output, voltages);
    }

    // Wyjście obwodu: równanie, warunki, rozwiązanie.
    private static Answer Respond(CircuitTask task, Circuit circuit, TimeExpr forcing)
    {
        // Równanie (sprawdza obwód).
        CircuitEquation equation = CircuitEquation.Of(circuit);
        // Transmitancja.
        RationalFunction transfer = equation.Transfer();
        // Obwód bez cewek i kondensatorów: wyjście proporcjonalne do wejścia.
        if (equation.Order < 1)
        {
            // Wynik.
            return new Answer(equation, null, [], [], forcing.Times(transfer), false);
        }

        // Wyrazy wymuszenia.
        ImmutableArray<ParamTimeTerm> terms = forcing.ToTerms() ?? throw new ArgumentException("Wymuszenie z impulsem albo opóźnieniem nie jest jeszcze obsługiwane w obwodach. Podaj wymuszenie bez δ(t) i bez przesunięć.", nameof(task));
        // Transformata wymuszenia.
        RationalFunction image = terms.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // Warunki początkowe wyjścia w 0⁺.
        ImmutableArray<RationalFunction> conditions = Conditions(task, circuit, equation, transfer * image);
        // Równanie z wymuszeniem.
        LinearOde ode = equation.ToOde(forcing)!;
        // Rozwiązanie metodą operatorową.
        if (!OdeSolver.TrySolve(ode, conditions, out OdeSolution? solution, out string? error))
        {
            // Polski komunikat solvera.
            throw new ArgumentException(error, nameof(task));
        }

        // Symulacja dla wartości liczbowych.
        bool simulated = OdeSimulation.Agrees(ode, conditions, solution.Result) == true;
        // Odpowiedź.
        return new Answer(equation, ode, conditions, [.. solution.Solution.Steps], TimeExpr.From(solution.Result), simulated);
    }

    // Warunki y⁽ᵏ⁾(0⁺): ze stanu zerowego twierdzeniem o wartości początkowej albo z zadania.
    private static ImmutableArray<RationalFunction> Conditions(CircuitTask task, Circuit circuit, CircuitEquation equation, RationalFunction image)
    {
        // Niezerowe warunki z zadania.
        KeyValuePair<string, RationalFunction>[] given = [.. task.InitialValues.Where(pair => !pair.Value.IsZero)];
        // Stan zerowy.
        if (given.Length == 0)
        {
            // Warunki.
            List<RationalFunction> values = [];
            // Transformata kolejnej pochodnej.
            RationalFunction current = image;
            // Każda pochodna poniżej rzędu.
            for (int k = 0; k < equation.Order; k++)
            {
                // Wartość początkowa z twierdzenia.
                ValueTheoremResult value = ValueTheorems.Initial(current);
                // Brak wartości (impuls w 0).
                if (value.Value is not { } found)
                {
                    // Polski komunikat.
                    throw new ArgumentException("Wyjście ma w chwili 0 impuls (transformata nie jest właściwa), więc warunku w 0⁺ nie da się podać. Zmień wyjście albo wymuszenie.", nameof(task));
                }

                // Dopisujemy.
                values.Add(found);
                // Transformata pochodnej dla t > 0: s·Y − y(0⁺).
                current = (RationalFunction.Of(Symbol.S) * current) - found;
            }

            // Warunki.
            return [.. values];
        }

        // Wyjście: zmienna stanu jedynego elementu reaktancyjnego obwodu pierwszego rzędu.
        CircuitOutput output = circuit.Output!;
        // Element wyjścia.
        CircuitPart? part = circuit.Find(output.Part ?? string.Empty);
        // Zmienna stanu na wyjściu.
        bool state = (output.Kind, part) is (OutputKind.PartVoltage, CapacitorPart) or (OutputKind.PartCurrent, InductorPart);
        // Jedyny niezerowy warunek dotyczy wyjścia.
        if (equation.Order == 1 && state && given is [{ Key: var name, Value: var start }] && name == part!.Name)
        {
            // Warunek z zadania.
            return [start];
        }

        // Inne przypadki później (równania stanu).
        throw new ArgumentException("Niezerowe warunki początkowe obsługuję na razie, gdy wyjściem jest napięcie kondensatora albo prąd cewki obwodu pierwszego rzędu. Podaj warunki zerowe albo wybierz to wyjście.", nameof(task));
    }

    // Krok warunków początkowych.
    private static SolutionStep InitialStep(int number, CircuitTask task, Answer answer, MathNode y)
    {
        // Opis.
        RichTextBuilder text = new();
        // Stan zerowy.
        if (task.InitialValues.Values.All(value => value.IsZero))
        {
            // Zasada.
            text.AddText("Warunek zerowy dotyczy zmiennych stanu: kondensatory nienaładowane (u_C(0⁻) = 0) i cewki bez prądu (i_L(0⁻) = 0), a nie samego wyjścia. ")
                .AddText("Wartości wyjścia w 0⁺ liczymy z twierdzenia o wartości początkowej: y(0⁺) = lim sY(s) dla s → ∞, gdzie Y(s) = G(s)·E(s); dla pochodnej to samo z s·Y(s) − y(0⁺).");
        }
        // Warunek z zadania.
        else
        {
            // Z treści.
            text.AddText("Napięcie kondensatora (prąd cewki) nie zmienia się skokiem, więc wartość w 0⁺ jest równa wartości z treści zadania.");
        }

        // Wzory warunków.
        MathNode[] formulas = [.. answer.Conditions.Select((value, order) => MathNode.EquationOf(new MathNode.OneSided(order == 0 ? Of(y, "0") : new MathNode.Function(TextFormatter.Format(new MathNode.Derivative(y, order)), new MathNode.Number(BigRational.Zero))), CircuitTransfer.Display(value)))];
        // Krok.
        return new SolutionStep(number, "Warunki początkowe", "circuit.response.initial", text.Build(), formulas);
    }

    // Napięcia pozostałych elementów, z krokiem; w jednym oczku z prawa napięciowego.
    private static ImmutableSortedDictionary<string, TimeExpr> Others(CircuitTask task, Circuit circuit, TimeExpr forcing, Answer answer, List<SolutionStep> steps)
    {
        // Wyjście.
        CircuitOutput output = circuit.Output!;
        // Oczko.
        IReadOnlyList<(PassivePart Part, int Sign)>? loop = CircuitEquation.LoopOf(circuit);
        // Napięcia.
        SortedDictionary<string, TimeExpr> voltages = new(StringComparer.Ordinal);
        // Oczko z dwoma elementami i napięciem elementu na wyjściu: drugie napięcie z prawa napięciowego.
        if (loop is [_, _] && output.Kind == OutputKind.PartVoltage && loop.FirstOrDefault(item => item.Part.Name == output.Part) is { Part: not null } target)
        {
            // Drugi element.
            (PassivePart other, int sign) = loop.First(item => item.Part.Name != output.Part);
            // e = s₁u₁ + s₂u₂, więc u_inny = s_inny·(e − s_wy·y).
            TimeExpr voltage = (forcing - answer.Output.Times(RationalFunction.Constant(target.Sign))).Times(RationalFunction.Constant(sign));
            // Zapisujemy.
            voltages[other.Name] = voltage;
            // Wzór ogólny.
            MathNode e = LinearOde.SymbolOf(circuit.InputSource!.Name);
            // Wyjście.
            MathNode y = LinearOde.SymbolOf(answer.Equation.Unknown);
            // Różnica.
            MathNode general = MathNode.SumOf(MathNode.Plus(e), new MathNode.SumTerm(target.Sign > 0, y));
            // Wzory.
            MathNode[] formulas = [MathNode.EquationOf(new MathNode.Symbol("u", other.Name), sign > 0 ? general : MathNode.Negate(new MathNode.Group(general))), MathNode.EquationOf(Of(new MathNode.Symbol("u", other.Name), "t"), TimeFolding.Of(voltage) ?? voltage.ToMathNode())];
            // Sprawdzenie własnym równaniem przy stanie zerowym.
            string verdict = Verify(task, circuit, forcing, other, voltage);
            // Krok.
            steps.Add(new SolutionStep(steps.Count + 1, "Napięcie drugiego elementu", "circuit.response.others",
                new RichTextBuilder().AddText("Z prawa napięciowego Kirchhoffa dla oczka: napięcie źródła jest sumą napięć elementów, więc napięcie drugiego elementu to różnica napięcia źródła i wyjścia.").Build(),
                formulas, kind: StepKind.Step, verdict: verdict));
        }

        // Napięcia.
        return voltages.ToImmutableSortedDictionary(StringComparer.Ordinal);
    }

    // Sprawdza napięcie elementu jego własnym równaniem (tylko przy stanie zerowym).
    private static string Verify(CircuitTask task, Circuit circuit, TimeExpr forcing, PassivePart part, TimeExpr voltage)
    {
        // Przy niezerowych warunkach tylko prawo napięciowe.
        if (task.InitialValues.Values.Any(value => !value.IsZero))
        {
            // Opis.
            return "Wynik z prawa napięciowego Kirchhoffa.";
        }

        // Własne równanie elementu.
        TimeExpr own = Respond(task with { InitialValues = ImmutableSortedDictionary<string, RationalFunction>.Empty }, circuit.WithOutput(CircuitOutput.VoltageOf(part.Name)), forcing).Output;
        // Porównanie.
        return own == voltage ? "Sprawdzenie: to samo napięcie wychodzi z równania wejścia-wyjścia tego elementu." : "Napięcie z równania elementu jest inne: to błąd programu, zgłoś go razem z obwodem.";
    }

    // Krok sprawdzenia: podstawienie do równania, warunki i symulacja.
    private static SolutionStep CheckStep(int number, Answer answer)
    {
        // Opis.
        RichTextBuilder text = new RichTextBuilder().AddText("Podstawiamy wynik do równania: lewa strona musi być równa prawej dla każdego t > 0, a wartości w 0⁺ warunkom początkowym. ");
        // Wynik podstawienia.
        bool equation = answer.Ode is not { } ode || Substituted(ode, answer.Output);
        // Warunki.
        bool initial = answer.Conditions.Select((value, order) => Value(answer.Output.Derivative(order)) == value).All(same => same);
        // Symulacja.
        if (answer.Simulated)
        {
            // Opis symulacji.
            text.AddText("Dla wartości liczbowych równanie scałkowaliśmy też numerycznie (metoda Rungego-Kutty); przebieg zgadza się z wynikiem.");
        }

        // Werdykt.
        string verdict = equation && initial ? "Wynik spełnia równanie i warunki początkowe." : "Wynik nie spełnia równania albo warunków: to błąd programu, zgłoś go razem z obwodem.";
        // Krok.
        return new SolutionStep(number, "Sprawdzenie", "circuit.response.check", text.Build(), [], kind: StepKind.Check, verdict: verdict);
    }

    // Czy wynik spełnia równanie (lewa strona = prawa dla t > 0).
    private static bool Substituted(LinearOde ode, TimeExpr output)
    {
        // Lewa strona.
        TimeExpr left = ode.Coefficients.Select((value, order) => output.Derivative(order).Times(value)).Aggregate(TimeExpr.Zero, (sum, term) => sum + term);
        // Równość z prawą stroną.
        return left == TimeExpr.From(ode.Forcing);
    }

    // Wartość funkcji w 0⁺.
    private static RationalFunction Value(TimeExpr function) => function.ToTerms() is { } terms ? TimeCalculus.ValueAtZero(terms) : RationalFunction.Zero;

    // y(t), e(t).
    private static MathNode Of(MathNode name, string argument = "t") => new MathNode.Function(TextFormatter.Format(name), argument == "t" ? new MathNode.Symbol("t") : new MathNode.Number(BigInteger(argument)));

    // Liczba z napisu.
    private static BigRational BigInteger(string text) => new(System.Numerics.BigInteger.Parse(text, CultureInfo.InvariantCulture));

    // Ten sam krok z nowym numerem.
    private static SolutionStep Renumber(SolutionStep step, int number) =>
        new(number, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict);

    // Wyjście: równanie, równanie z wymuszeniem, warunki, kroki solvera, wynik, czy symulacja się zgadza.
    private sealed record Answer(CircuitEquation Equation, LinearOde? Ode, ImmutableArray<RationalFunction> Conditions, ImmutableArray<SolutionStep> Steps, TimeExpr Output, bool Simulated);
}
