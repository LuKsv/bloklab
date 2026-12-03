using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>An immutable directed signal-flow graph with adjacency lists in branch insertion order.</summary>
public sealed class SignalFlowGraph
{
    private readonly ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> _incoming;
    private readonly ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> _outgoing;

    /// <summary>Creates a graph from nodes and branches, preserving their supplied order.</summary>
    /// <param name="nodes">Graph nodes in stable order.</param>
    /// <param name="branches">Graph branches in stable order.</param>
    /// <exception cref="ArgumentException">An identifier is duplicated or a branch endpoint is missing.</exception>
    public SignalFlowGraph(IEnumerable<SignalFlowNode> nodes, IEnumerable<SignalFlowBranch> branches)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(branches);
        Nodes = [.. nodes];
        Branches = [.. branches];

        if (Nodes.Any(node => node is null))
        {
            throw new ArgumentException("Węzły grafu nie mogą zawierać pustych pozycji.", nameof(nodes));
        }

        if (Branches.Any(branch => branch is null))
        {
            throw new ArgumentException("Gałęzie grafu nie mogą zawierać pustych pozycji.", nameof(branches));
        }

        EnsureUnique(Nodes.Select(node => node.Id), nameof(nodes));
        EnsureUnique(Branches.Select(branch => branch.Id), nameof(branches));
        HashSet<string> nodeIds = Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (SignalFlowBranch branch in Branches)
        {
            if (branch.Gain is null)
            {
                throw new ArgumentException("Wzmocnienie gałęzi nie może być puste.", nameof(branches));
            }

            if (!nodeIds.Contains(branch.FromNodeId) || !nodeIds.Contains(branch.ToNodeId))
            {
                throw new ArgumentException("Każda gałąź musi wskazywać istniejące węzły grafu.", nameof(branches));
            }
        }

        _outgoing = BuildAdjacency(Nodes, Branches, outgoing: true);
        _incoming = BuildAdjacency(Nodes, Branches, outgoing: false);
    }

    /// <summary>Graph nodes in the order supplied to the constructor.</summary>
    public ImmutableArray<SignalFlowNode> Nodes { get; }

    /// <summary>Graph branches in the order supplied to the constructor.</summary>
    public ImmutableArray<SignalFlowBranch> Branches { get; }

    /// <summary>Returns outgoing branches in graph insertion order.</summary>
    /// <param name="nodeId">Identifier of the node.</param>
    /// <exception cref="KeyNotFoundException">The node does not exist.</exception>
    public ImmutableArray<SignalFlowBranch> OutgoingBranches(string nodeId) => GetAdjacency(_outgoing, nodeId);

    /// <summary>Returns incoming branches in graph insertion order.</summary>
    /// <param name="nodeId">Identifier of the node.</param>
    /// <exception cref="KeyNotFoundException">The node does not exist.</exception>
    public ImmutableArray<SignalFlowBranch> IncomingBranches(string nodeId) => GetAdjacency(_incoming, nodeId);

    private static ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> BuildAdjacency(
        ImmutableArray<SignalFlowNode> nodes,
        ImmutableArray<SignalFlowBranch> branches,
        bool outgoing)
    {
        ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>>.Builder adjacency =
            ImmutableDictionary.CreateBuilder<string, ImmutableArray<SignalFlowBranch>>(StringComparer.Ordinal);
        foreach (SignalFlowNode node in nodes)
        {
            adjacency.Add(node.Id, [.. branches.Where(branch =>
                (outgoing ? branch.FromNodeId : branch.ToNodeId) == node.Id)]);
        }

        return adjacency.ToImmutable();
    }

    private static ImmutableArray<SignalFlowBranch> GetAdjacency(
        ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> adjacency,
        string nodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        return adjacency.TryGetValue(nodeId, out ImmutableArray<SignalFlowBranch> branches)
            ? branches
            : throw new KeyNotFoundException($"Nie znaleziono węzła grafu o Id „{nodeId}”.");
    }

    private static void EnsureUnique(IEnumerable<string> identifiers, string parameterName)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string identifier in identifiers)
        {
            if (string.IsNullOrWhiteSpace(identifier) || !seen.Add(identifier))
            {
                throw new ArgumentException("Id węzłów i gałęzi muszą być niepuste i unikalne.", parameterName);
            }
        }
    }
}
