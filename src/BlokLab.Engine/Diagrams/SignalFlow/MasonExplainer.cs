// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Builds a step-by-step explanation of a Mason result.</summary>
// Kroki rozwiązania wzorem Masona; klasa statyczna.
public static class MasonExplainer
{
    /// <summary>Explains the paths, loops, determinants, cofactors, and transfer result.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="result">Result produced by <see cref="MasonSolver"/>.</param>
    /// <returns>A solution with formula steps and references to diagram elements.</returns>
    /// <exception cref="ArgumentException">The result has no source graph.</exception>
    // Buduje rozwiązanie z wyniku Masona.
    public static Solution Explain(Diagram diagram, MasonResult result)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Graf albo błąd.
        SignalFlowGraph graph = result.Graph
            ?? throw new ArgumentException("Wynik nie zawiera grafu potrzebnego do utworzenia objaśnienia.", nameof(result));
        // Węzły po id.
        Dictionary<string, SignalFlowNode> nodes = graph.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        // Sześć kroków.
        ImmutableArray<SolutionStep>.Builder steps = ImmutableArray.CreateBuilder<SolutionStep>(6);

        // Krok 1: ścieżki.
        steps.Add(ExplainPaths(result.Paths, nodes));
        // Krok 2: pętle.
        steps.Add(ExplainLoops(result.Loops, nodes));
        // Krok 3: pętle niestykające się.
        steps.Add(ExplainNonTouching(result.NonTouching, result.Loops));
        // Krok 4: Δ.
        steps.Add(ExplainDelta(result.Delta));
        // Krok 5: Δk.
        steps.Add(ExplainDeltaK(result.DeltaK));
        // Krok 6: wynik.
        steps.Add(ExplainResult(result, nodes));

        // Wynik końcowy (osobliwy albo transmitancja).
        MathNode finalResult = result.IsSingular || result.IsSingularAfterSubstitution
            ? new MathNode.Text("Układ osobliwy")
            : DisplayBuilder.FromRational(result.ValueSubstitutedResult ?? result.Result!);
        // Tytuł.
        string title = string.IsNullOrWhiteSpace(diagram.Title)
            ? $"Transmitancja {result.OutputName}/{result.InputName}"
            : diagram.Title;
        // Ostrzeżenia.
        string[] warnings = result.Message is null ? [] : [result.Message];
        // Rozwiązanie.
        return new Solution(title, "Wzór Masona", steps, finalResult, warnings);
    }

    // Krok ze ścieżkami w przód.
    private static SolutionStep ExplainPaths(
        ImmutableArray<ForwardPath> paths,
        Dictionary<string, SignalFlowNode> nodes)
    {
        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        // Brak ścieżek…
        if (paths.IsEmpty)
        {
            // …komunikat…
            body.AddText("Nie znaleziono drogi od wejścia do wyjścia.");
            // …krok.
            return new SolutionStep(1, "Ścieżki w przód", "mason.paths", body.Build());
        }

        // Wstęp.
        body.AddText("Proste drogi od wejścia do wyjścia: ");
        // Dla każdej ścieżki…
        for (int index = 0; index < paths.Length; index++)
        {
            // …ścieżka…
            ForwardPath path = paths[index];
            // …nie pierwsza…
            if (index > 0)
            {
                // …separator.
                body.AddText("; ");
            }

            // …nazwa P1, P2…
            string pathName = $"P{index + 1}";
            // …węzły…
            ImmutableArray<SignalFlowNode> pathNodes = [.. path.NodeIds.Select(nodeId => nodes[nodeId])];
            // …droga tekstem…
            string route = string.Join(" → ", pathNodes.Select(node => node.Name));
            // …odnośnik do elementów…
            body.AddText($"{pathName}: ").AddReference(
                pathNodes.Where(node => node.Element is not null).Select(node => node.Element!.Id),
                route);
            // …wzór wzmocnienia.
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text(pathName),
                DisplayBuilder.FromPolynomial(SignedPolynomial(path.Gain, path.Sign))));
        }

        // Krok.
        return new SolutionStep(1, "Ścieżki w przód", "mason.paths", body.Build(), formulas);
    }

    // Krok z pętlami.
    private static SolutionStep ExplainLoops(
        ImmutableArray<SignalFlowLoop> loops,
        Dictionary<string, SignalFlowNode> nodes)
    {
        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        // Brak pętli…
        if (loops.IsEmpty)
        {
            // …komunikat…
            body.AddText("Schemat nie zawiera pętli.");
            // …krok.
            return new SolutionStep(2, "Pętle", "mason.loops", body.Build());
        }

        // Wstęp.
        body.AddText("Znalezione pętle: ");
        // Dla każdej pętli…
        for (int index = 0; index < loops.Length; index++)
        {
            // …pętla…
            SignalFlowLoop loop = loops[index];
            // …nie pierwsza…
            if (index > 0)
            {
                // …separator.
                body.AddText("; ");
            }

            // …nazwa L1, L2…
            string loopName = $"L{index + 1}";
            // …węzły…
            ImmutableArray<SignalFlowNode> loopNodes = [.. loop.NodeIds.Select(nodeId => nodes[nodeId])];
            // …droga…
            string route = string.Join(" → ", loopNodes.Select(node => node.Name));
            // …z powrotem do początku…
            route = $"{route} → {loopNodes[0].Name}";
            // …odnośnik…
            body.AddText($"{loopName}: ").AddReference(
                loopNodes.Where(node => node.Element is not null).Select(node => node.Element!.Id),
                route);
            // …wzór wzmocnienia.
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text(loopName),
                DisplayBuilder.FromPolynomial(SignedPolynomial(loop.Gain, loop.Sign))));
        }

        // Krok.
        return new SolutionStep(2, "Pętle", "mason.loops", body.Build(), formulas);
    }

    // Krok z pętlami niestykającymi się.
    private static SolutionStep ExplainNonTouching(
        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets,
        ImmutableArray<SignalFlowLoop> loops)
    {
        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        // Brak zbiorów…
        if (sets.IsEmpty)
        {
            // …komunikat…
            body.AddText("Nie ma par pętli, które nie stykają się w żadnym węźle.");
            // …krok.
            return new SolutionStep(3, "Pętle niestykające się", "mason.non-touching", body.Build());
        }

        // Wstęp.
        body.AddText("Zbiory pętli bez wspólnych węzłów: ");
        // Numery pętli.
        Dictionary<SignalFlowLoop, int> loopNumbers = loops
            .Select((loop, index) => (loop, number: index + 1))
            .ToDictionary(item => item.loop, item => item.number);
        // Dla każdego zbioru…
        for (int setIndex = 0; setIndex < sets.Length; setIndex++)
        {
            // …zbiór…
            ImmutableArray<SignalFlowLoop> set = sets[setIndex];
            // …nie pierwszy…
            if (setIndex > 0)
            {
                // …separator.
                body.AddText("; ");
            }

            // …etykiety…
            string labels = string.Join(" · ", set.Select(loop => $"L{loopNumbers[loop]}"));
            // …tekst…
            body.AddText($"({labels})");
            // …iloczyn wzmocnień…
            Monomial gain = set.Aggregate(Monomial.One, (product, loop) => product * loop.Gain);
            // …znak (parzystość i znaki pętli)…
            Sign sign = set.Aggregate(set.Length % 2 == 0 ? Sign.Plus : Sign.Minus, (product, loop) => Multiply(product, loop.Sign));
            // …wzór.
            formulas.Add(DisplayBuilder.FromPolynomial(SignedPolynomial(gain, sign)));
        }

        // Krok.
        return new SolutionStep(3, "Pętle niestykające się", "mason.non-touching", body.Build(), formulas);
    }

    // Krok z wyznacznikiem Δ.
    private static SolutionStep ExplainDelta(LoopDeterminant delta)
    {
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Wyznacznik tworzymy naprzemiennie: odejmujemy pojedyncze pętle, dodajemy pary niestykające się i kontynuujemy tę zasadę.")
            .Build();
        // Wzór.
        MathNode formula = MathNode.EquationOf(new MathNode.Text("Δ"), DisplayBuilder.FromPolynomial(delta.Polynomial));
        // Krok.
        return new SolutionStep(4, "Wyznacznik Δ", "mason.delta", body, [formula]);
    }

    // Krok z Δk.
    private static SolutionStep ExplainDeltaK(ImmutableArray<LoopDeterminant> deltaK)
    {
        // Opis.
        RichText body = new RichTextBuilder()
            .AddText("Dla każdej ścieżki uwzględniamy tylko pętle, które nie mają z nią wspólnych węzłów.")
            .Build();
        // Wzory.
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>(deltaK.Length);
        // Dla każdej ścieżki…
        for (int index = 0; index < deltaK.Length; index++)
        {
            // …Δk.
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text($"Δ{index + 1}"),
                DisplayBuilder.FromPolynomial(deltaK[index].Polynomial)));
        }

        // Krok.
        return new SolutionStep(5, "Δk", "mason.delta-k", body, formulas);
    }

    // Krok z wynikiem.
    private static SolutionStep ExplainResult(MasonResult result, Dictionary<string, SignalFlowNode> nodes)
    {
        // Opis.
        RichTextBuilder body = new();
        // Wzory.
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        // Id elementów wejścia i wyjścia.
        string[] endpoints = [.. nodes.Values
            .Where(node => node.Name == result.InputName || node.Name == result.OutputName + "*")
            .Where(node => node.Element is not null)
            .Select(node => node.Element!.Id)];

        // Osobliwy…
        if (result.IsSingular)
        {
            // …komunikat…
            body.AddText(result.Message ?? "Układ jest osobliwy.");
            // …odnośnik…
            body.AddReference(endpoints, $"{result.InputName} → {result.OutputName}");
            // …wzór…
            formulas.Add(new MathNode.Text("Układ osobliwy"));
            // …krok.
            return new SolutionStep(6, "Wynik", "mason.result", body.Build(), formulas);
        }

        // Symbol Y/U.
        MathNode transfer = TransferSymbol(result.OutputName, result.InputName);
        // The formula with values is shown only when some block has a value; otherwise it would repeat the first one.
        bool hasValues = result.ValueSubstitutedResult is not null && result.ValueSubstitutedResult != result.Result;
        // Opis zależny od wartości.
        body.AddText(hasValues
            ? "Najpierw wyznaczamy wynik w atomach bloków, a następnie podstawiamy przypisane wartości. Para: "
            : "Podstawiamy ścieżki i wyznaczniki do wzoru Masona. Para: ");
        // Wynik w atomach.
        formulas.Add(MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.Result!)));
        // Z wartościami…
        if (hasValues)
        {
            // …drugi wzór.
            formulas.Add(MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.ValueSubstitutedResult!)));
        }

        // Komunikat…
        if (result.Message is not null)
        {
            // …dopisujemy.
            body.AddText(result.Message);
        }

        // Odnośnik.
        body.AddReference(endpoints, $"{result.InputName} → {result.OutputName}");
        // Krok.
        return new SolutionStep(6, "Wynik", "mason.result", body.Build(), formulas);
    }

    // Symbol Y/U.
    private static MathNode TransferSymbol(string outputName, string inputName) =>
        new MathNode.Fraction(MathNode.FromSymbol(new Symbol(outputName)), MathNode.FromSymbol(new Symbol(inputName)));

    // Wielomian ze znakiem.
    private static Polynomial SignedPolynomial(Monomial gain, Sign sign) => Polynomial.FromTerms(
        [(gain, sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);

    // Iloczyn znaków.
    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;

}
