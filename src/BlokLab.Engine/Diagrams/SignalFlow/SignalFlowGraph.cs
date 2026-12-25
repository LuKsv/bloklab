// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>An immutable directed signal-flow graph with adjacency lists in branch insertion order.</summary>
// Graf przepływu sygnałów: węzły i gałęzie.
public sealed class SignalFlowGraph
{
    // Gałęzie wchodzące do węzłów.
    private readonly ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> _incoming;
    // Gałęzie wychodzące.
    private readonly ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> _outgoing;

    /// <summary>Creates a graph from nodes and branches, preserving their supplied order.</summary>
    /// <param name="nodes">Graph nodes in stable order.</param>
    /// <param name="branches">Graph branches in stable order.</param>
    /// <exception cref="ArgumentException">An identifier is duplicated or a branch endpoint is missing.</exception>
    // Konstruktor: sprawdza i zapamiętuje.
    public SignalFlowGraph(IEnumerable<SignalFlowNode> nodes, IEnumerable<SignalFlowBranch> branches)
    {
        // Węzły nie mogą być null.
        ArgumentNullException.ThrowIfNull(nodes);
        // Gałęzie nie mogą być null.
        ArgumentNullException.ThrowIfNull(branches);
        // Węzły.
        Nodes = [.. nodes];
        // Gałęzie.
        Branches = [.. branches];

        // Pusty węzeł…
        if (Nodes.Any(node => node is null))
        {
            // …błąd.
            throw new ArgumentException("Węzły grafu nie mogą zawierać pustych pozycji.", nameof(nodes));
        }

        // Pusta gałąź…
        if (Branches.Any(branch => branch is null))
        {
            // …błąd.
            throw new ArgumentException("Gałęzie grafu nie mogą zawierać pustych pozycji.", nameof(branches));
        }

        // Unikalne id węzłów.
        EnsureUnique(Nodes.Select(node => node.Id), nameof(nodes));
        // Unikalne id gałęzi.
        EnsureUnique(Branches.Select(branch => branch.Id), nameof(branches));
        // Id węzłów.
        HashSet<string> nodeIds = Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        // Dla każdej gałęzi…
        foreach (SignalFlowBranch branch in Branches)
        {
            // …brak wzmocnienia…
            if (branch.Gain is null)
            {
                // …błąd…
                throw new ArgumentException("Wzmocnienie gałęzi nie może być puste.", nameof(branches));
            }

            // …nieznany węzeł…
            if (!nodeIds.Contains(branch.FromNodeId) || !nodeIds.Contains(branch.ToNodeId))
            {
                // …błąd.
                throw new ArgumentException("Każda gałąź musi wskazywać istniejące węzły grafu.", nameof(branches));
            }
        }

        // Wychodzące.
        _outgoing = BuildAdjacency(Nodes, Branches, outgoing: true);
        // Wchodzące.
        _incoming = BuildAdjacency(Nodes, Branches, outgoing: false);
    }

    /// <summary>Graph nodes in the order supplied to the constructor.</summary>
    // Węzły.
    public ImmutableArray<SignalFlowNode> Nodes { get; }

    /// <summary>Graph branches in the order supplied to the constructor.</summary>
    // Gałęzie.
    public ImmutableArray<SignalFlowBranch> Branches { get; }

    /// <summary>Returns outgoing branches in graph insertion order.</summary>
    /// <param name="nodeId">Identifier of the node.</param>
    /// <exception cref="KeyNotFoundException">The node does not exist.</exception>
    // Gałęzie wychodzące z węzła.
    public ImmutableArray<SignalFlowBranch> OutgoingBranches(string nodeId) => GetAdjacency(_outgoing, nodeId);

    /// <summary>Returns incoming branches in graph insertion order.</summary>
    /// <param name="nodeId">Identifier of the node.</param>
    /// <exception cref="KeyNotFoundException">The node does not exist.</exception>
    // Gałęzie wchodzące do węzła.
    public ImmutableArray<SignalFlowBranch> IncomingBranches(string nodeId) => GetAdjacency(_incoming, nodeId);

    // Buduje listy sąsiedztwa.
    private static ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> BuildAdjacency(
        ImmutableArray<SignalFlowNode> nodes,
        ImmutableArray<SignalFlowBranch> branches,
        bool outgoing)
    {
        // Słownik.
        ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>>.Builder adjacency =
            ImmutableDictionary.CreateBuilder<string, ImmutableArray<SignalFlowBranch>>(StringComparer.Ordinal);
        // Dla każdego węzła…
        foreach (SignalFlowNode node in nodes)
        {
            // …jego gałęzie.
            adjacency.Add(node.Id, [.. branches.Where(branch =>
                (outgoing ? branch.FromNodeId : branch.ToNodeId) == node.Id)]);
        }

        // Słownik.
        return adjacency.ToImmutable();
    }

    // Sąsiedzi albo błąd.
    private static ImmutableArray<SignalFlowBranch> GetAdjacency(
        ImmutableDictionary<string, ImmutableArray<SignalFlowBranch>> adjacency,
        string nodeId)
    {
        // Id nie może być null.
        ArgumentNullException.ThrowIfNull(nodeId);
        // Sąsiedzi albo błąd.
        return adjacency.TryGetValue(nodeId, out ImmutableArray<SignalFlowBranch> branches)
            ? branches
            : throw new KeyNotFoundException($"Nie znaleziono węzła grafu o Id „{nodeId}”.");
    }

    // Sprawdza, czy id są niepuste i unikalne.
    private static void EnsureUnique(IEnumerable<string> identifiers, string parameterName)
    {
        // Widziane.
        HashSet<string> seen = new(StringComparer.Ordinal);
        // Dla każdego…
        foreach (string identifier in identifiers)
        {
            // …puste albo powtórzone…
            if (string.IsNullOrWhiteSpace(identifier) || !seen.Add(identifier))
            {
                // …błąd.
                throw new ArgumentException("Id węzłów i gałęzi muszą być niepuste i unikalne.", parameterName);
            }
        }
    }
}
