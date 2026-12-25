// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Solves a selected input-to-output transfer using Mason's gain formula.</summary>
// Wzór Masona: G = Σ P_k·Δ_k / Δ; klasa statyczna.
public static class MasonSolver
{
    /// <summary>Builds a graph and computes its reduced exact symbolic transfer function.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <param name="input">Name or identifier of the input element.</param>
    /// <param name="output">Name or identifier of the output element.</param>
    /// <returns>Paths, loops, determinant terms, path cofactors, and the reduced result.</returns>
    // Liczy transmitancję wzorem Masona.
    public static MasonResult Solve(Diagram diagram, string input, string output)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Graf.
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input, output);
        // Źródło.
        SignalFlowNode source = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Source);
        // Ujście.
        SignalFlowNode sink = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Sink);
        // Ścieżki.
        ImmutableArray<ForwardPath> paths = ForwardPathFinder.Find(graph, source.Id, sink.Id);
        // Pętle.
        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);
        // Pętle nie stykające się.
        ImmutableArray<ImmutableArray<SignalFlowLoop>> nonTouching = NonTouchingLoopSetFinder.Find(loops);
        // Δ.
        LoopDeterminant delta = LoopDeterminantCalculator.Calculate(loops);
        // Δk.
        ImmutableArray<LoopDeterminant> deltaK = LoopDeterminantCalculator.CalculateForPaths(loops, paths);
        // Licznik.
        Polynomial numerator = Polynomial.Zero;

        // Dla każdej ścieżki…
        for (int index = 0; index < paths.Length; index++)
        {
            // …ścieżka…
            ForwardPath path = paths[index];
            // …wzmocnienie ze znakiem…
            Polynomial pathGain = Polynomial.FromTerms(
                [(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
            // …P_k·Δ_k.
            numerator += pathGain * deltaK[index].Polynomial;
        }

        // Δ = 0…
        if (delta.Polynomial.IsZero)
        {
            // …osobliwy.
            return new MasonResult(
                source.Name,
                sink.Element!.Name,
                paths,
                loops,
                nonTouching,
                delta,
                deltaK,
                null,
                "Układ jest osobliwy: wyznacznik Δ jest równy zero, więc nie można wyznaczyć transmitancji.")
            {
                // Graf.
                Graph = graph,
            };
        }

        // Brak ścieżek…
        if (paths.IsEmpty)
        {
            // …zero.
            MasonResult noPath = new(
                source.Name,
                sink.Element!.Name,
                paths,
                loops,
                nonTouching,
                delta,
                deltaK,
                RationalFunction.Zero,
                $"Brak drogi od wejścia {source.Name} do wyjścia {sink.Element!.Name}; transmitancja wynosi 0.");
            // Wynik.
            return noPath with { ValueSubstitutedResult = RationalFunction.Zero, Graph = graph };
        }

        // Transmitancja.
        RationalFunction result = new(numerator, delta.Polynomial);
        // Po podstawieniu wartości.
        RationalFunction? withValues = MasonValueSubstitutor.Substitute(result, diagram);
        // Wynik.
        MasonResult solved = new(
            source.Name,
            sink.Element!.Name,
            paths,
            loops,
            nonTouching,
            delta,
            deltaK,
            result,
            withValues is null ? MasonValueSubstitutor.SingularAfterSubstitutionMessage : null);
        // Z wartościami.
        return solved with
        {
            // Wynik z wartościami.
            ValueSubstitutedResult = withValues,
            // Czy osobliwy po podstawieniu.
            IsSingularAfterSubstitution = withValues is null,
            // Graf.
            Graph = graph,
        };
    }

    /// <summary>Solves every input-to-output pair in diagram order.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <returns>One Mason result for each declared input and output pair.</returns>
    // Wszystkie pary wejście–wyjście.
    public static ImmutableArray<MasonResult> SolveAll(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wyniki.
        ImmutableArray<MasonResult>.Builder results = ImmutableArray.CreateBuilder<MasonResult>();
        // Dla każdego wejścia…
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            // …i wyjścia…
            foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
            {
                // …Mason.
                results.Add(Solve(diagram, input.Name, output.Name));
            }
        }

        // Wyniki.
        return results.ToImmutable();
    }
}
