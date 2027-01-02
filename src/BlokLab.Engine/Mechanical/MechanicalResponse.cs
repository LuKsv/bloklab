// Biblioteki: kolekcje niezmienne, algebra, wzory, transformaty, równania i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The response of a mechanical system to the forcing (MEC-006, docs/MATH.md §14.4): X(s) from the table, Y(s) = G(s)·X(s) at
/// zero initial values, the partial fractions and the table, the result in a box; the force in a part (F_k = k·y) the same way;
/// the check: the result satisfies the input-output equation and its values at 0⁺, and ℒ{y(t)} = G(s)·X(s).
/// </summary>
// Odpowiedź układu mechanicznego na wymuszenie.
public sealed class MechanicalResponse
{
    // Kroki rozkładu brane z rozwiązania równania.
    private static readonly string[] Taken = ["ulamki", "tablica", "wynik"];

    // Konstruktor prywatny.
    private MechanicalResponse(Solution solution, ImmutableArray<TimeExpr> outputs)
    {
        // Rozwiązanie.
        Solution = solution;
        // Przebiegi wyjść.
        Outputs = outputs;
    }

    /// <summary>The steps of the response.</summary>
    // Rozwiązanie krok po kroku.
    public Solution Solution { get; }

    /// <summary>The time functions of the outputs, in the order of the outputs.</summary>
    // Przebiegi wyjść.
    public ImmutableArray<TimeExpr> Outputs { get; }

    /// <summary>The time function of the first output.</summary>
    // Przebieg pierwszego wyjścia.
    public TimeExpr Output => Outputs[0];

    /// <summary>Solves the response; throws <see cref="ArgumentException"/> with a Polish message when it cannot.</summary>
    // Liczy odpowiedź.
    public static MechanicalResponse Solve(MechanicalTask task)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Wymuszenie.
        TimeExpr forcing = task.Forcing ?? throw new ArgumentException("Zadanie nie ma wymuszenia. Dopisz na przykład „x(t) = 2*t” albo „F(t) = 1”.", nameof(task));
        // Wejście.
        MechanicalInput input = task.System.Input ?? throw new ArgumentException("Układ nie ma wejścia.", nameof(task));
        // Transmitancje.
        MechanicalTransfer transfer = MechanicalTransfer.Of(task.System) ?? throw new ArgumentException("Równania punktów nie mają jednego rozwiązania: sprawdź, czy każdy punkt jest połączony ze ścianą albo z wejściem.", nameof(task));
        // Wyrazy wymuszenia.
        ImmutableArray<ParamTimeTerm> terms = forcing.ToTerms() ?? throw new ArgumentException("Wymuszenie z impulsem albo opóźnieniem nie jest jeszcze obsługiwane w układach mechanicznych. Podaj wymuszenie bez δ(t) i bez przesunięć.", nameof(task));
        // Transformata wymuszenia.
        RationalFunction image = terms.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // Nazwa wejścia w równaniu.
        string inputName = InputLabel(input);
        // Sygnał wejścia w czasie.
        MathNode x = new MathNode.Function(TextFormatter.Format(LinearOde.SymbolOf(inputName)), new MathNode.Symbol("t"));
        // Transformata wejścia.
        MathNode xs = MechanicalSignals.Transform(MechanicalSignals.InputName(input));
        // Kroki.
        List<SolutionStep> steps = [];
        // Krok wymuszenia.
        steps.Add(new SolutionStep(1, "Wymuszenie i jego transformata", "mech.response.input",
            // Opis.
            new RichTextBuilder().AddText($"Transformatę wymuszenia bierzemy z tablicy: {MechanicalSignals.InputName(input)}(s) = ℒ{{{TextFormatter.Format(x)}}}.").Build(),
            // Wzory.
            [MathNode.EquationOf(x, forcing.ToMathNode()), MathNode.EquationOf(xs, new MathNode.Function("ℒ", x, FunctionBrackets.Curly), CircuitLoopResponse.Transforms(terms))]));
        // Przebiegi wyjść.
        List<TimeExpr> outputs = [];
        // Wynik sprawdzenia.
        bool checks = true;
        // Każde wyjście.
        for (int index = 0; index < task.System.Outputs.Length; index++)
        {
            // Wyjście.
            MechanicalOutput output = task.System.Outputs[index];
            // Odpowiedź wyjścia.
            (TimeExpr response, bool check) = Respond(task.System, output, transfer.Outputs[index], inputName, forcing, image, xs, steps);
            // Zapamiętujemy.
            outputs.Add(response);
            // Sprawdzenie.
            checks &= check;
        }

        // Krok sprawdzenia.
        steps.Add(new SolutionStep(steps.Count + 1, "Sprawdzenie", "mech.response.check",
            // Opis.
            new RichTextBuilder().AddText("Podstawiamy wynik do równania wejścia-wyjścia: lewa strona musi być równa prawej dla każdego t > 0, a wartości w 0⁺ muszą wynikać z twierdzenia o wartości początkowej. Transformata wyniku musi być równa G(s)·X(s).").Build(),
            // Bez wzorów.
            [],
            // Rodzaj i werdykt.
            kind: StepKind.Check, verdict: checks ? "Wynik spełnia równanie i warunki początkowe." : "Wynik nie spełnia równania: to błąd programu, zgłoś go razem z układem."));
        // Pierwsze wyjście w ramce.
        MathNode y = LinearOde.SymbolOf(task.System.Outputs[0].Label);
        // Wynik.
        MathNode result = new MathNode.Boxed(MathNode.EquationOf(new MathNode.Function(TextFormatter.Format(y), new MathNode.Symbol("t")), TimeFolding.Of(outputs[0]) ?? outputs[0].ToMathNode()));
        // Rozwiązanie.
        Solution solution = new($"Odpowiedź układu: {TextFormatter.Format(y)}(t)", "Metoda operatorowa", steps, result, checks ? [] : ["Sprawdzenie wyniku się nie powiodło."], ["podstawienie do równania", "wartości początkowe", "transformata wyniku"]);
        // Odpowiedź.
        return new MechanicalResponse(solution, [.. outputs]);
    }

    // Nazwa wejścia w równaniu: x, v_u, F.
    private static string InputLabel(MechanicalInput input) => input.Kind switch
    {
        // Przemieszczenie.
        MechanicalInputKind.Displacement => input.Point,
        // Prędkość.
        MechanicalInputKind.Velocity => "v_" + input.Point,
        // Siła.
        _ => input.Name,
    };

    // Odpowiedź jednego wyjścia: kroki i przebieg.
    private static (TimeExpr Output, bool Check) Respond(MechanicalSystem system, MechanicalOutput output, RationalFunction g, string inputName, TimeExpr forcing, RationalFunction image, MathNode xs, List<SolutionStep> steps)
    {
        // Transformata wyjścia.
        MathNode ys = MechanicalSignals.Transform(MechanicalSignals.OutputName(output));
        // Wzory kroku.
        List<MathNode> formulas = [];
        // Siła w elemencie: jej wzór.
        if (output.Kind == MechanicalOutputKind.Force && system.Find(output.Target) is TwoPointPart part)
        {
            // F_k = k·y.
            formulas.Add(MathNode.EquationOf(MechanicalSignals.ForceOf(part), MechanicalExplainer.ForceExpression(part)));
        }

        // Y(s) = G(s)X(s).
        formulas.Add(MathNode.EquationOf(ys, MathNode.ProductOf(new MathNode.Function(output.Kind == MechanicalOutputKind.Force ? "G_F" : "G", MechanicalSignals.SNode), xs), MathNode.ProductOf(new MathNode.Group(CircuitTransfer.Display(g)), new MathNode.Group(CircuitTransfer.Display(image)))));
        // Krok transformaty wyjścia.
        steps.Add(new SolutionStep(steps.Count + 1, output.Kind == MechanicalOutputKind.Force ? "Siła w elemencie" : "Transformata wyjścia", output.Kind == MechanicalOutputKind.Force ? "mech.response.force" : "mech.response.output",
            // Opis.
            new RichTextBuilder().AddText(output.Kind == MechanicalOutputKind.Force
                // Siła.
                ? "Siłę w elemencie liczymy z jego równania i z transmitancji siły względem wejścia; przy zerowych warunkach początkowych jej transformata to transmitancja razy transformata wymuszenia."
                // Wyjście.
                : "Przy zerowych warunkach początkowych transformata wyjścia jest iloczynem transmitancji i transformaty wymuszenia.").Build(),
            // Wzory.
            formulas));
        // Równanie wejścia-wyjścia z transmitancji.
        CircuitEquation equation = CircuitEquation.FromTransfer(output.Label, inputName, g);
        // Równanie stałe (wyjście proporcjonalne do wejścia).
        if (equation.ToOde(forcing) is not { } ode)
        {
            // Przebieg.
            TimeExpr scaled = forcing.Times(g);
            // Krok wyniku.
            steps.Add(new SolutionStep(steps.Count + 1, "Wynik", "wynik", new RichTextBuilder().AddText("Wyjście jest proporcjonalne do wejścia.").Build(), [MathNode.EquationOf(new MathNode.Function(output.Label, new MathNode.Symbol("t")), scaled.ToMathNode())]));
            // Wynik.
            return (scaled, true);
        }

        // Warunki w 0⁺ z twierdzenia o wartości początkowej.
        ImmutableArray<RationalFunction> conditions = Conditions(g * image, ode.Order);
        // Rozwiązanie równania.
        if (!OdeSolver.TrySolve(ode, conditions, out OdeSolution? solution, out string? error))
        {
            // Polski komunikat.
            throw new ArgumentException(error);
        }

        // Kroki rozkładu i tablicy.
        SolutionStep[] taken = [.. solution.Solution.Steps.Where(step => Taken.Contains(step.RuleId))];
        // Kroki w kolejności.
        foreach (SolutionStep step in taken.Length == Taken.Length ? taken : [.. solution.Solution.Steps])
        {
            // Nowy numer.
            steps.Add(new SolutionStep(steps.Count + 1, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict));
        }

        // Przebieg.
        TimeExpr result = TimeExpr.From(solution.Result);
        // Podstawienie do równania.
        bool substituted = ode.Coefficients.Select((value, order) => result.Derivative(order).Times(value)).Aggregate(TimeExpr.Zero, (sum, term) => sum + term) == TimeExpr.From(ode.Forcing);
        // Warunki w 0⁺.
        bool initial = conditions.Select((value, order) => (result.Derivative(order).ToTerms() is { } items ? TimeCalculus.ValueAtZero(items) : RationalFunction.Zero) == value).All(same => same);
        // Transformata wyniku.
        bool transform = solution.Result.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()) == g * image;
        // Wynik i sprawdzenie.
        return (result, substituted && initial && transform);
    }

    // Wartości wyjścia i pochodnych w 0⁺ z twierdzenia o wartości początkowej.
    private static ImmutableArray<RationalFunction> Conditions(RationalFunction image, int order)
    {
        // Wartości.
        List<RationalFunction> values = [];
        // Bieżąca transformata.
        RationalFunction current = image;
        // Każda pochodna.
        for (int k = 0; k < order; k++)
        {
            // Wartość w 0⁺.
            ValueTheoremResult value = ValueTheorems.Initial(current);
            // Impuls w zerze.
            if (value.Value is not { } found)
            {
                // Komunikat.
                throw new ArgumentException("Wyjście ma w chwili 0 impuls (transformata nie jest właściwa), więc warunku w 0⁺ nie da się podać. Zmień wyjście albo wymuszenie.");
            }

            // Zapamiętujemy.
            values.Add(found);
            // Transformata pochodnej.
            current = (MechanicalTransfer.S * current) - found;
        }

        // Wartości.
        return [.. values];
    }
}
