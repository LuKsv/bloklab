using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Solves a selected input-to-output transfer using Mason's gain formula.</summary>
public static class MasonSolver
{
    /// <summary>Builds a graph and computes its reduced exact symbolic transfer function.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <param name="input">Name or identifier of the input element.</param>
    /// <param name="output">Name or identifier of the output element.</param>
    /// <returns>Paths, loops, determinant terms, path cofactors, and the reduced result.</returns>
    public static MasonResult Solve(Diagram diagram, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input, output);
        SignalFlowNode source = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Source);
        SignalFlowNode sink = graph.Nodes.Single(node => node.Kind == SignalFlowNodeKind.Sink);
        ImmutableArray<ForwardPath> paths = ForwardPathFinder.Find(graph, source.Id, sink.Id);
        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);
        ImmutableArray<ImmutableArray<SignalFlowLoop>> nonTouching = NonTouchingLoopSetFinder.Find(loops);
        LoopDeterminant delta = LoopDeterminantCalculator.Calculate(loops);
        ImmutableArray<LoopDeterminant> deltaK = LoopDeterminantCalculator.CalculateForPaths(loops, paths);
        Polynomial numerator = Polynomial.Zero;

        for (int index = 0; index < paths.Length; index++)
        {
            ForwardPath path = paths[index];
            Polynomial pathGain = Polynomial.FromTerms(
                [(path.Gain, path.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);
            numerator += pathGain * deltaK[index].Polynomial;
        }

        if (delta.Polynomial.IsZero)
        {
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
                Graph = graph,
            };
        }

        if (paths.IsEmpty)
        {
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
            return noPath with { ValueSubstitutedResult = RationalFunction.Zero, Graph = graph };
        }

        RationalFunction result = new(numerator, delta.Polynomial);
        RationalFunction? withValues = MasonValueSubstitutor.Substitute(result, diagram);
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
        return solved with
        {
            ValueSubstitutedResult = withValues,
            IsSingularAfterSubstitution = withValues is null,
            Graph = graph,
        };
    }

    /// <summary>Solves every input-to-output pair in diagram order.</summary>
    /// <param name="diagram">Diagram to solve.</param>
    /// <returns>One Mason result for each declared input and output pair.</returns>
    public static ImmutableArray<MasonResult> SolveAll(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ImmutableArray<MasonResult>.Builder results = ImmutableArray.CreateBuilder<MasonResult>();
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
            {
                results.Add(Solve(diagram, input.Name, output.Name));
            }
        }

        return results.ToImmutable();
    }
}
