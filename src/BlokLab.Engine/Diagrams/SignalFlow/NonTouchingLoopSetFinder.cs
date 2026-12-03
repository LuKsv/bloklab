using System.Collections.Immutable;
using System.Numerics;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds all sets of pairwise non-touching loops using arbitrary-width bit masks.</summary>
public static class NonTouchingLoopSetFinder
{
    /// <summary>Finds all pairwise non-touching loop sets of size two or greater.</summary>
    /// <param name="loops">Loops in their stable graph order.</param>
    /// <returns>Loop sets in backtracking order, each retaining the supplied loop order.</returns>
    public static ImmutableArray<ImmutableArray<SignalFlowLoop>> Find(IEnumerable<SignalFlowLoop> loops)
    {
        ArgumentNullException.ThrowIfNull(loops);
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        if (orderedLoops.Any(loop => loop is null))
        {
            throw new ArgumentException("Lista pętli nie może zawierać pustych pozycji.", nameof(loops));
        }

        Dictionary<string, int> nodeIndices = new(StringComparer.Ordinal);
        foreach (SignalFlowLoop loop in orderedLoops)
        {
            foreach (string nodeId in loop.NodeIds)
            {
                if (!nodeIndices.ContainsKey(nodeId))
                {
                    nodeIndices.Add(nodeId, nodeIndices.Count);
                }
            }
        }

        BigInteger[] masks = orderedLoops.Select(loop => loop.NodeIds.Aggregate(
            BigInteger.Zero,
            (mask, nodeId) => mask | (BigInteger.One << nodeIndices[nodeId]))).ToArray();
        ImmutableArray<ImmutableArray<SignalFlowLoop>>.Builder sets = ImmutableArray.CreateBuilder<ImmutableArray<SignalFlowLoop>>();
        List<SignalFlowLoop> selected = [];

        Search(0, BigInteger.Zero);
        return sets.ToImmutable();

        void Search(int firstCandidate, BigInteger occupiedNodes)
        {
            for (int index = firstCandidate; index < orderedLoops.Length; index++)
            {
                if (!(masks[index] & occupiedNodes).IsZero)
                {
                    continue;
                }

                selected.Add(orderedLoops[index]);
                if (selected.Count >= 2)
                {
                    sets.Add([.. selected]);
                }

                Search(index + 1, occupiedNodes | masks[index]);
                selected.RemoveAt(selected.Count - 1);
            }
        }
    }
}
