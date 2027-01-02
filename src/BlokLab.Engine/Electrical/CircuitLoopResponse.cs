// Biblioteki: algebra, wzory, funkcje czasu i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// The response of a single loop as in the classes (ELE-023): the equation of the loop and the input, E(s) from the table, then
/// U(s) = G(s)·E(s) at zero initial values; when the law has de/dt (a capacitor and no inductor), the transform with
/// ℒ{de/dt} = sE(s) − e(0) and ℒ{du/dt} = sU(s) − u(0), where the initial values cancel because e(0) = u_R(0) + u_C(0) and
/// u_C(0) = 0. The partial fractions and the result come from the operator method, and the result must agree with G(s)·E(s).
/// </summary>
// Odpowiedź jednego oczka tokiem z zajęć.
internal static class CircuitLoopResponse
{
    // Reguły kroków solvera, które przejmujemy: rozkład, tablica i wynik.
    private static readonly string[] Taken = ["ulamki", "tablica", "wynik"];

    // Zmienna s jako wzór.
    private static MathNode S { get; } = new MathNode.Symbol("s");

    // Czas t jako wzór.
    private static MathNode T { get; } = new MathNode.Symbol("t");

    /// <summary>The steps up to the result, or null when the circuit is not such a loop, the state is not zero or the results differ.</summary>
    // Kroki odpowiedzi albo null, gdy tok z oczka się nie nadaje.
    internal static List<SolutionStep>? Steps(CircuitTask task, TimeExpr forcing, IReadOnlyList<SolutionStep> solver, TimeExpr output)
    {
        // Tylko stan zerowy (kondensatory nienaładowane, cewki bez prądu).
        if (task.InitialValues.Values.Any(value => !value.IsZero) || CircuitLoopTransfer.ModelOf(task.Circuit) is not { } model)
        {
            // Inny tok.
            return null;
        }

        // Wyrazy wymuszenia i wyniku.
        if (forcing.ToTerms() is not { } inputs || output.ToTerms() is not { } outputs)
        {
            // Bez transformat.
            return null;
        }

        // E(s).
        RationalFunction image = inputs.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        // U(s) = G(s)·E(s).
        RationalFunction response = model.Transfer * image;
        // Kroki solvera: rozkład, tablica, wynik.
        SolutionStep[] taken = [.. solver.Where(step => Taken.Contains(step.RuleId))];
        // Wynik musi być zgodny z G(s)·E(s), a solver musi mieć te kroki.
        if (taken.Length != Taken.Length || outputs.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace()) != response)
        {
            // Inny tok.
            return null;
        }

        // Kroki.
        List<SolutionStep> steps = [];
        // Wymuszenie e(t).
        MathNode e = new MathNode.Function(CircuitLoopTransfer.FunctionName(model.Source.Name), T);
        // Wyjście y.
        MathNode y = LinearOde.SymbolOf(CircuitEquation.UnknownOf(model.Output));
        // E(s).
        MathNode es = new MathNode.Function(CircuitTransfer.InputName(model.Source), S);
        // Y(s).
        MathNode ys = new MathNode.Function(CircuitTransfer.OutputName(model.Output), S);
        // Równanie oczka: dᵏe/dtᵏ = Σ c·dⁿy/dtⁿ.
        MathNode equation = MathNode.EquationOf(CircuitLoopTransfer.Leibniz(e, model.Shift),
            MathNode.SumOf(model.Terms.Select(term => new MathNode.SumTerm(false, CircuitLoopTransfer.Over(term.Value, CircuitLoopTransfer.Leibniz(y, term.Order + model.Shift))))));
        // Krok 1: równanie i wymuszenie.
        steps.Add(new SolutionStep(1, "Równanie oczka i wymuszenie", "circuit.response.loop.equation",
            new RichTextBuilder().AddText("Korzystamy z równania oczka z prawa napięciowego Kirchhoffa i z zadanego wymuszenia.").Build(),
            [equation, MathNode.EquationOf(e, forcing.ToMathNode())], new CircuitSnapshot(task.Circuit, Operator: false)));
        // Krok 2: transformata wymuszenia.
        steps.Add(new SolutionStep(2, "Transformata wymuszenia", "circuit.response.loop.input",
            new RichTextBuilder().AddText($"Transformatę wymuszenia bierzemy z tablicy: {CircuitTransfer.InputName(model.Source)}(s) = ℒ{{{TextFormatter.Format(e)}}}.").Build(),
            [MathNode.EquationOf(es, Laplace(e), Transforms(inputs))]));
        // G(s)·E(s) = U(s).
        MathNode product = MathNode.EquationOf(ys, MathNode.ProductOf(new MathNode.Function("G", S), es),
            MathNode.ProductOf(new MathNode.Group(CircuitTransfer.Display(model.Transfer)), new MathNode.Group(Transforms(inputs))));
        // Pochodna wymuszenia w równaniu pierwszego rzędu: tok z e(0).
        if (model.Shift == 1 && model.Terms.All(term => term.Order <= 0))
        {
            // Kroki z wartościami początkowymi.
            steps.AddRange(WithInitialValues(steps.Count + 1, model, e, y, es, ys, product));
        }
        // Bez pochodnej wymuszenia: od razu U(s) = G(s)·E(s).
        else
        {
            // Krok 3: transformata wyjścia.
            steps.Add(new SolutionStep(3, "Transformata wyjścia", "circuit.response.loop.output",
                new RichTextBuilder().AddText("Przy zerowych warunkach początkowych (kondensatory nienaładowane, cewki bez prądu) transformata wyjścia jest iloczynem transmitancji i transformaty wymuszenia.").Build(),
                [product]));
        }

        // Rozkład, transformata odwrotna i wynik z metody operatorowej.
        steps.AddRange(taken.Select(step => new SolutionStep(steps.Count + 1, step.Title, step.RuleId, step.Body, step.Formulas, step.Snapshot, step.Highlights, step.Legend, step.Kind, step.Verdict)));
        // Kroki.
        return steps;
    }

    // Transformata z wartościami początkowymi i ich skrócenie (e(0) = u_R(0) + u_C(0), u_C(0) = 0).
    private static IEnumerable<SolutionStep> WithInitialValues(int number, CircuitLoopTransfer.LoopModel model, MathNode e, MathNode y, MathNode es, MathNode ys, MathNode product)
    {
        // e(0).
        MathNode e0 = AtZero(e);
        // y(0).
        MathNode y0 = AtZero(y);
        // Reguły transformaty pochodnej.
        MathNode[] rules =
        [
            // ℒ{de/dt} = sE(s) − e(0).
            MathNode.EquationOf(Laplace(CircuitLoopTransfer.Leibniz(e, 1)), Minus(MathNode.ProductOf(S, es), e0)),
            // ℒ{dy/dt} = sY(s) − y(0).
            MathNode.EquationOf(Laplace(CircuitLoopTransfer.Leibniz(y, 1)), Minus(MathNode.ProductOf(S, ys), y0)),
        ];
        // Prawa strona: wyrazy z pochodną mają (sY(s) − y(0)), pozostałe Y(s).
        MathNode right = MathNode.SumOf(model.Terms.Select(term => new MathNode.SumTerm(false, term.Order == 0
            // c·(sY(s) − y(0)).
            ? Scaled(term.Value, new MathNode.Group(Minus(MathNode.ProductOf(S, ys), y0)))
            // c·Y(s).
            : CircuitLoopTransfer.Over(term.Value, ys))));
        // Równanie w dziedzinie s.
        MathNode transformed = MathNode.EquationOf(Minus(MathNode.ProductOf(S, es), e0), right);
        // Krok: transformata równania.
        yield return new SolutionStep(number, "Transformata równania", "circuit.response.loop.transform",
            new RichTextBuilder().AddText("Przekształcamy równanie oczka. Transformata pochodnej ma wartość początkową: ℒ{de/dt} = sE(s) − e(0) i tak samo dla wyjścia.").Build(),
            [.. rules, transformed]);
        // Napięcia elementów w chwili 0.
        MathNode law = MathNode.EquationOf(e0, MathNode.SumOf(model.Parts.Select(part => new MathNode.SumTerm(false, AtZero(CircuitLoopTransfer.VoltageOf(part))))));
        // Wartość e(0) przez wyjście: Σ c·y(0) po elementach bez kondensatora.
        MathNode through = MathNode.SumOf(model.Terms.Where(term => term.Order == 0).Select(term => new MathNode.SumTerm(false, Scaled(term.Value, y0))));
        // Kondensatory nienaładowane.
        IEnumerable<MathNode> capacitors = model.Parts.OfType<CapacitorPart>().Select(part => MathNode.EquationOf(AtZero(CircuitLoopTransfer.VoltageOf(part)), new MathNode.Number(BigRational.Zero)));
        // Po skróceniu: sE(s) = Y(s)·(…).
        MathNode reduced = MathNode.EquationOf(MathNode.ProductOf(S, es), MathNode.ProductOf(ys, new MathNode.Group(CircuitLoopTransfer.SPolynomial(model.Denominator))));
        // Krok: skrócenie wartości początkowych.
        yield return new SolutionStep(number + 1, "Skracamy wartości początkowe", "circuit.response.loop.initial",
            new RichTextBuilder().AddText("Prawo napięciowe Kirchhoffa w chwili 0: napięcie źródła jest sumą napięć elementów. Kondensator jest nienaładowany, więc e(0) jest równe wyrazom z wartością początkową wyjścia i po obu stronach równania się skracają. Zostaje wyjście razy nawias, a po podzieleniu transmitancja razy wymuszenie.").Build(),
            [law, .. capacitors, MathNode.EquationOf(e0, through), reduced, product]);
    }

    // Suma transformat wyrazów wymuszenia z ich znakami: u₀/s − RCu₀/(RCs + 1).
    internal static MathNode Transforms(IEnumerable<ParamTimeTerm> terms)
    {
        // Wyrazy sumy.
        List<MathNode.SumTerm> parts = [];
        // Każdy wyraz wymuszenia.
        foreach (MathNode image in terms.Select(term => CircuitTransfer.Display(term.ToLaplace())))
        {
            // Suma (także sam minus) daje swoje wyrazy, reszta z plusem.
            parts.AddRange(image is MathNode.Sum sum ? sum.Terms : [new MathNode.SumTerm(false, image)]);
        }

        // Jeden wyraz bez sumy.
        return parts is [{ Negative: false } single] ? single.Node : MathNode.SumOf(parts);
    }

    // Wyraz w chwili 0: u_R(0), e(0).
    private static MathNode AtZero(MathNode node) => new MathNode.Function(node is MathNode.Function function ? function.Name : TextFormatter.Format(node), new MathNode.Number(BigRational.Zero));

    // ℒ{wyraz}.
    private static MathNode Laplace(MathNode node) => new MathNode.Function("ℒ", node, FunctionBrackets.Curly);

    // a − b.
    private static MathNode Minus(MathNode left, MathNode right) => MathNode.SumOf(MathNode.Plus(left), new MathNode.SumTerm(true, right));

    // Współczynnik razy wyraz (1 bez liczby).
    private static MathNode Scaled(RationalFunction value, MathNode node) => CircuitLoopTransfer.Times(value, node);
}
