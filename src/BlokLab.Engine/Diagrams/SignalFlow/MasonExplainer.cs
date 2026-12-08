using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Builds a step-by-step explanation of a Mason result.</summary>
public static class MasonExplainer
{
    /// <summary>Explains the paths, loops, determinants, cofactors, and transfer result.</summary>
    /// <param name="diagram">Diagram being solved.</param>
    /// <param name="result">Result produced by <see cref="MasonSolver"/>.</param>
    /// <returns>A solution with formula steps and references to diagram elements.</returns>
    /// <exception cref="ArgumentException">The result has no source graph.</exception>
    public static Solution Explain(Diagram diagram, MasonResult result)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(result);
        SignalFlowGraph graph = result.Graph
            ?? throw new ArgumentException("Wynik nie zawiera grafu potrzebnego do utworzenia objaśnienia.", nameof(result));
        Dictionary<string, SignalFlowNode> nodes = graph.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        ImmutableArray<SolutionStep>.Builder steps = ImmutableArray.CreateBuilder<SolutionStep>(6);

        steps.Add(ExplainPaths(result.Paths, nodes));
        steps.Add(ExplainLoops(result.Loops, nodes));
        steps.Add(ExplainNonTouching(result.NonTouching, result.Loops));
        steps.Add(ExplainDelta(result.Delta));
        steps.Add(ExplainDeltaK(result.DeltaK));
        steps.Add(ExplainResult(result, nodes));

        MathNode finalResult = result.IsSingular || result.IsSingularAfterSubstitution
            ? new MathNode.Text("Układ osobliwy")
            : DisplayBuilder.FromRational(result.ValueSubstitutedResult ?? result.Result!);
        string title = string.IsNullOrWhiteSpace(diagram.Title)
            ? $"Transmitancja {result.OutputName}/{result.InputName}"
            : diagram.Title;
        string[] warnings = result.Message is null ? [] : [result.Message];
        return new Solution(title, "Wzór Masona", steps, finalResult, warnings);
    }

    private static SolutionStep ExplainPaths(
        ImmutableArray<ForwardPath> paths,
        Dictionary<string, SignalFlowNode> nodes)
    {
        RichTextBuilder body = new();
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        if (paths.IsEmpty)
        {
            body.AddText("Nie znaleziono drogi od wejścia do wyjścia.");
            return new SolutionStep(1, "Ścieżki w przód", "mason.paths", body.Build());
        }

        body.AddText("Proste drogi od wejścia do wyjścia: ");
        for (int index = 0; index < paths.Length; index++)
        {
            ForwardPath path = paths[index];
            if (index > 0)
            {
                body.AddText("; ");
            }

            string pathName = $"P{index + 1}";
            ImmutableArray<SignalFlowNode> pathNodes = [.. path.NodeIds.Select(nodeId => nodes[nodeId])];
            string route = string.Join(" → ", pathNodes.Select(node => node.Name));
            body.AddText($"{pathName}: ").AddReference(
                pathNodes.Where(node => node.Element is not null).Select(node => node.Element!.Id),
                route);
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text(pathName),
                DisplayBuilder.FromPolynomial(SignedPolynomial(path.Gain, path.Sign))));
        }

        return new SolutionStep(1, "Ścieżki w przód", "mason.paths", body.Build(), formulas);
    }

    private static SolutionStep ExplainLoops(
        ImmutableArray<SignalFlowLoop> loops,
        Dictionary<string, SignalFlowNode> nodes)
    {
        RichTextBuilder body = new();
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        if (loops.IsEmpty)
        {
            body.AddText("Schemat nie zawiera pętli.");
            return new SolutionStep(2, "Pętle", "mason.loops", body.Build());
        }

        body.AddText("Znalezione pętle: ");
        for (int index = 0; index < loops.Length; index++)
        {
            SignalFlowLoop loop = loops[index];
            if (index > 0)
            {
                body.AddText("; ");
            }

            string loopName = $"L{index + 1}";
            ImmutableArray<SignalFlowNode> loopNodes = [.. loop.NodeIds.Select(nodeId => nodes[nodeId])];
            string route = string.Join(" → ", loopNodes.Select(node => node.Name));
            route = $"{route} → {loopNodes[0].Name}";
            body.AddText($"{loopName}: ").AddReference(
                loopNodes.Where(node => node.Element is not null).Select(node => node.Element!.Id),
                route);
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text(loopName),
                DisplayBuilder.FromPolynomial(SignedPolynomial(loop.Gain, loop.Sign))));
        }

        return new SolutionStep(2, "Pętle", "mason.loops", body.Build(), formulas);
    }

    private static SolutionStep ExplainNonTouching(
        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets,
        ImmutableArray<SignalFlowLoop> loops)
    {
        RichTextBuilder body = new();
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        if (sets.IsEmpty)
        {
            body.AddText("Nie ma par pętli, które nie stykają się w żadnym węźle.");
            return new SolutionStep(3, "Pętle niestykające się", "mason.non-touching", body.Build());
        }

        body.AddText("Zbiory pętli bez wspólnych węzłów: ");
        Dictionary<SignalFlowLoop, int> loopNumbers = loops
            .Select((loop, index) => (loop, number: index + 1))
            .ToDictionary(item => item.loop, item => item.number);
        for (int setIndex = 0; setIndex < sets.Length; setIndex++)
        {
            ImmutableArray<SignalFlowLoop> set = sets[setIndex];
            if (setIndex > 0)
            {
                body.AddText("; ");
            }

            string labels = string.Join(" · ", set.Select(loop => $"L{loopNumbers[loop]}"));
            body.AddText($"({labels})");
            Monomial gain = set.Aggregate(Monomial.One, (product, loop) => product * loop.Gain);
            Sign sign = set.Aggregate(set.Length % 2 == 0 ? Sign.Plus : Sign.Minus, (product, loop) => Multiply(product, loop.Sign));
            formulas.Add(DisplayBuilder.FromPolynomial(SignedPolynomial(gain, sign)));
        }

        return new SolutionStep(3, "Pętle niestykające się", "mason.non-touching", body.Build(), formulas);
    }

    private static SolutionStep ExplainDelta(LoopDeterminant delta)
    {
        RichText body = new RichTextBuilder()
            .AddText("Wyznacznik tworzymy naprzemiennie: odejmujemy pojedyncze pętle, dodajemy pary niestykające się i kontynuujemy tę zasadę.")
            .Build();
        MathNode formula = MathNode.EquationOf(new MathNode.Text("Δ"), DisplayBuilder.FromPolynomial(delta.Polynomial));
        return new SolutionStep(4, "Wyznacznik Δ", "mason.delta", body, [formula]);
    }

    private static SolutionStep ExplainDeltaK(ImmutableArray<LoopDeterminant> deltaK)
    {
        RichText body = new RichTextBuilder()
            .AddText("Dla każdej ścieżki uwzględniamy tylko pętle, które nie mają z nią wspólnych węzłów.")
            .Build();
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>(deltaK.Length);
        for (int index = 0; index < deltaK.Length; index++)
        {
            formulas.Add(MathNode.EquationOf(
                new MathNode.Text($"Δ{index + 1}"),
                DisplayBuilder.FromPolynomial(deltaK[index].Polynomial)));
        }

        return new SolutionStep(5, "Δk", "mason.delta-k", body, formulas);
    }

    private static SolutionStep ExplainResult(MasonResult result, Dictionary<string, SignalFlowNode> nodes)
    {
        RichTextBuilder body = new();
        ImmutableArray<MathNode>.Builder formulas = ImmutableArray.CreateBuilder<MathNode>();
        string[] endpoints = [.. nodes.Values
            .Where(node => node.Name == result.InputName || node.Name == result.OutputName + "*")
            .Where(node => node.Element is not null)
            .Select(node => node.Element!.Id)];

        if (result.IsSingular)
        {
            body.AddText(result.Message ?? "Układ jest osobliwy.");
            body.AddReference(endpoints, $"{result.InputName} → {result.OutputName}");
            formulas.Add(new MathNode.Text("Układ osobliwy"));
            return new SolutionStep(6, "Wynik", "mason.result", body.Build(), formulas);
        }

        MathNode transfer = TransferSymbol(result.OutputName, result.InputName);
        // The formula with values is shown only when some block has a value; otherwise it would repeat the first one.
        bool hasValues = result.ValueSubstitutedResult is not null && result.ValueSubstitutedResult != result.Result;
        body.AddText(hasValues
            ? "Najpierw wyznaczamy wynik w atomach bloków, a następnie podstawiamy przypisane wartości. Para: "
            : "Podstawiamy ścieżki i wyznaczniki do wzoru Masona. Para: ");
        formulas.Add(MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.Result!)));
        if (hasValues)
        {
            formulas.Add(MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.ValueSubstitutedResult!)));
        }

        if (result.Message is not null)
        {
            body.AddText(result.Message);
        }

        body.AddReference(endpoints, $"{result.InputName} → {result.OutputName}");
        return new SolutionStep(6, "Wynik", "mason.result", body.Build(), formulas);
    }

    private static MathNode TransferSymbol(string outputName, string inputName) =>
        new MathNode.Fraction(MathNode.FromSymbol(new Symbol(outputName)), MathNode.FromSymbol(new Symbol(inputName)));

    private static Polynomial SignedPolynomial(Monomial gain, Sign sign) => Polynomial.FromTerms(
        [(gain, sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);

    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;

}
