using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds every simple directed cycle using Johnson's algorithm.</summary>
public static class LoopFinder
{
    /// <summary>Finds simple cycles once each in stable graph order.</summary>
    /// <param name="graph">Graph to search.</param>
    /// <param name="maxLoops">Maximum number of loops to return.</param>
    /// <returns>Simple cycles in Johnson traversal order.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLoops"/> is not positive.</exception>
    /// <exception cref="DiagramException">The loop limit is exceeded.</exception>
    public static ImmutableArray<SignalFlowLoop> Find(SignalFlowGraph graph, int maxLoops = 10_000)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLoops);

        Dictionary<string, int> nodeOrder = graph.Nodes
            .Select((node, index) => (node.Id, index))
            .ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        ImmutableArray<SignalFlowLoop>.Builder loops = ImmutableArray.CreateBuilder<SignalFlowLoop>();
        int minimumNodeIndex = 0;

        while (minimumNodeIndex < graph.Nodes.Length)
        {
            List<string>? component = FindCyclicComponent(graph, nodeOrder, minimumNodeIndex);
            if (component is null)
            {
                break;
            }

            string start = component.MinBy(nodeId => nodeOrder[nodeId])!;
            HashSet<string> componentNodes = component.ToHashSet(StringComparer.Ordinal);
            HashSet<string> blocked = new(StringComparer.Ordinal);
            Dictionary<string, List<string>> blockedBy = component.ToDictionary(
                nodeId => nodeId,
                _ => new List<string>(),
                StringComparer.Ordinal);
            Dictionary<string, HashSet<string>> blockedBySet = component.ToDictionary(
                nodeId => nodeId,
                _ => new HashSet<string>(StringComparer.Ordinal),
                StringComparer.Ordinal);
            List<string> nodeStack = [];
            List<SignalFlowBranch> branchStack = [];

            _ = Circuit(start, Monomial.One, Sign.Plus);
            minimumNodeIndex = nodeOrder[start] + 1;

            bool Circuit(string currentNodeId, Monomial gain, Sign sign)
            {
                bool foundCycle = false;
                nodeStack.Add(currentNodeId);
                blocked.Add(currentNodeId);

                foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                {
                    if (!componentNodes.Contains(branch.ToNodeId))
                    {
                        continue;
                    }

                    if (branch.ToNodeId == start)
                    {
                        if (loops.Count == maxLoops)
                        {
                            throw new DiagramException($"Liczba pętli przekroczyła limit {maxLoops}. Ogranicz liczbę elementów i sprzężeń w schemacie.");
                        }

                        loops.Add(new SignalFlowLoop(
                            [.. nodeStack],
                            [.. branchStack, branch],
                            gain * branch.Gain,
                            Multiply(sign, branch.Sign)));
                        foundCycle = true;
                    }
                    else if (!blocked.Contains(branch.ToNodeId))
                    {
                        branchStack.Add(branch);
                        if (Circuit(branch.ToNodeId, gain * branch.Gain, Multiply(sign, branch.Sign)))
                        {
                            foundCycle = true;
                        }

                        branchStack.RemoveAt(branchStack.Count - 1);
                    }
                }

                if (foundCycle)
                {
                    Unblock(currentNodeId);
                }
                else
                {
                    foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                    {
                        if (componentNodes.Contains(branch.ToNodeId)
                            && blockedBySet[branch.ToNodeId].Add(currentNodeId))
                        {
                            blockedBy[branch.ToNodeId].Add(currentNodeId);
                        }
                    }
                }

                nodeStack.RemoveAt(nodeStack.Count - 1);
                return foundCycle;
            }

            void Unblock(string nodeId)
            {
                if (!blocked.Remove(nodeId))
                {
                    return;
                }

                foreach (string dependent in blockedBy[nodeId])
                {
                    blockedBySet[nodeId].Remove(dependent);
                    Unblock(dependent);
                }

                blockedBy[nodeId].Clear();
            }
        }

        return loops.ToImmutable();
    }

    private static List<string>? FindCyclicComponent(
        SignalFlowGraph graph,
        Dictionary<string, int> nodeOrder,
        int minimumNodeIndex)
    {
        HashSet<string> visited = new(StringComparer.Ordinal);
        List<string> finished = [];

        void VisitForward(string nodeId)
        {
            visited.Add(nodeId);
            foreach (SignalFlowBranch branch in graph.OutgoingBranches(nodeId))
            {
                if (nodeOrder[branch.ToNodeId] >= minimumNodeIndex && visited.Add(branch.ToNodeId))
                {
                    VisitForward(branch.ToNodeId);
                }
            }

            finished.Add(nodeId);
        }

        foreach (SignalFlowNode node in graph.Nodes)
        {
            if (nodeOrder[node.Id] >= minimumNodeIndex && visited.Add(node.Id))
            {
                VisitForward(node.Id);
            }
        }

        visited.Clear();
        List<List<string>> components = [];
        for (int index = finished.Count - 1; index >= 0; index--)
        {
            string first = finished[index];
            if (!visited.Add(first))
            {
                continue;
            }

            List<string> component = [];
            Stack<string> pending = new();
            pending.Push(first);
            while (pending.TryPop(out string? current))
            {
                component.Add(current);
                foreach (SignalFlowBranch branch in graph.IncomingBranches(current))
                {
                    if (nodeOrder[branch.FromNodeId] >= minimumNodeIndex && visited.Add(branch.FromNodeId))
                    {
                        pending.Push(branch.FromNodeId);
                    }
                }
            }

            components.Add(component);
        }

        return components
            .Where(component => component.Count > 1 || graph.OutgoingBranches(component[0]).Any(branch => branch.ToNodeId == component[0]))
            .OrderBy(component => component.Min(nodeId => nodeOrder[nodeId]))
            .FirstOrDefault();
    }

    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
