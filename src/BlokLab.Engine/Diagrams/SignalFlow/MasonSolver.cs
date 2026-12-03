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

        RationalFunction result = new(numerator, delta.Polynomial);
        return new MasonResult(paths, loops, nonTouching, delta, deltaK, result);
    }
}
