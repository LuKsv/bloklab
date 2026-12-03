using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds simple forward paths in stable depth-first order.</summary>
public static class ForwardPathFinder
{
    /// <summary>Finds simple paths from a source node to a destination node.</summary>
    /// <param name="graph">Graph to search.</param>
    /// <param name="sourceNodeId">Identifier of the starting node.</param>
    /// <param name="destinationNodeId">Identifier of the destination node.</param>
    /// <param name="maxPaths">Maximum number of paths to return.</param>
    /// <returns>Paths in depth-first traversal order.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPaths"/> is not positive.</exception>
    /// <exception cref="DiagramException">An endpoint is missing or the path limit is exceeded.</exception>
    public static ImmutableArray<ForwardPath> Find(
        SignalFlowGraph graph,
        string sourceNodeId,
        string destinationNodeId,
        int maxPaths = 10_000)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(sourceNodeId);
        ArgumentNullException.ThrowIfNull(destinationNodeId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPaths);

        if (!graph.Nodes.Any(node => node.Id == sourceNodeId))
        {
            throw new DiagramException($"Nie znaleziono węzła początkowego „{sourceNodeId}” w grafie.");
        }

        if (!graph.Nodes.Any(node => node.Id == destinationNodeId))
        {
            throw new DiagramException($"Nie znaleziono węzła końcowego „{destinationNodeId}” w grafie.");
        }

        ImmutableArray<ForwardPath>.Builder paths = ImmutableArray.CreateBuilder<ForwardPath>();
        ImmutableArray<string>.Builder nodeIds = ImmutableArray.CreateBuilder<string>();
        ImmutableArray<SignalFlowBranch>.Builder branches = ImmutableArray.CreateBuilder<SignalFlowBranch>();
        HashSet<string> visited = new(StringComparer.Ordinal);
        Visit(sourceNodeId, Monomial.One, Sign.Plus);
        return paths.ToImmutable();

        void Visit(string currentNodeId, Monomial gain, Sign sign)
        {
            nodeIds.Add(currentNodeId);
            visited.Add(currentNodeId);

            if (currentNodeId == destinationNodeId)
            {
                if (paths.Count == maxPaths)
                {
                    throw new DiagramException($"Liczba ścieżek przekroczyła limit {maxPaths}. Ogranicz liczbę rozgałęzień w schemacie.");
                }

                paths.Add(new ForwardPath(nodeIds.ToImmutable(), branches.ToImmutable(), gain, sign));
            }
            else
            {
                foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                {
                    if (visited.Contains(branch.ToNodeId))
                    {
                        continue;
                    }

                    branches.Add(branch);
                    Visit(branch.ToNodeId, gain * branch.Gain, Multiply(sign, branch.Sign));
                    branches.RemoveAt(branches.Count - 1);
                }
            }

            visited.Remove(currentNodeId);
            nodeIds.RemoveAt(nodeIds.Count - 1);
        }
    }

    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
