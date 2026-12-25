// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds simple forward paths in stable depth-first order.</summary>
// Szukanie ścieżek w przód (przeszukiwanie w głąb); klasa statyczna.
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
    // Wszystkie ścieżki od źródła do ujścia (z limitem).
    public static ImmutableArray<ForwardPath> Find(
        SignalFlowGraph graph,
        string sourceNodeId,
        string destinationNodeId,
        int maxPaths = 10_000)
    {
        // Graf nie może być null.
        ArgumentNullException.ThrowIfNull(graph);
        // Źródło nie może być null.
        ArgumentNullException.ThrowIfNull(sourceNodeId);
        // Ujście nie może być null.
        ArgumentNullException.ThrowIfNull(destinationNodeId);
        // Limit dodatni.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPaths);

        // Brak źródła…
        if (!graph.Nodes.Any(node => node.Id == sourceNodeId))
        {
            // …błąd.
            throw new DiagramException($"Nie znaleziono węzła początkowego „{sourceNodeId}” w grafie.");
        }

        // Brak ujścia…
        if (!graph.Nodes.Any(node => node.Id == destinationNodeId))
        {
            // …błąd.
            throw new DiagramException($"Nie znaleziono węzła końcowego „{destinationNodeId}” w grafie.");
        }

        // Ścieżki.
        ImmutableArray<ForwardPath>.Builder paths = ImmutableArray.CreateBuilder<ForwardPath>();
        // Bieżące węzły.
        ImmutableArray<string>.Builder nodeIds = ImmutableArray.CreateBuilder<string>();
        // Bieżące gałęzie.
        ImmutableArray<SignalFlowBranch>.Builder branches = ImmutableArray.CreateBuilder<SignalFlowBranch>();
        // Odwiedzone.
        HashSet<string> visited = new(StringComparer.Ordinal);
        // Szukamy.
        Visit(sourceNodeId, Monomial.One, Sign.Plus);
        // Ścieżki.
        return paths.ToImmutable();

        // Funkcja lokalna: odwiedza węzeł.
        void Visit(string currentNodeId, Monomial gain, Sign sign)
        {
            // Dodajemy węzeł…
            nodeIds.Add(currentNodeId);
            // …odwiedzony.
            visited.Add(currentNodeId);

            // Ujście…
            if (currentNodeId == destinationNodeId)
            {
                // …limit…
                if (paths.Count == maxPaths)
                {
                    // …błąd…
                    throw new DiagramException($"Liczba ścieżek przekroczyła limit {maxPaths}. Ogranicz liczbę rozgałęzień w schemacie.");
                }

                // …ścieżka.
                paths.Add(new ForwardPath(nodeIds.ToImmutable(), branches.ToImmutable(), gain, sign));
            }
            // Inaczej…
            else
            {
                // …dla każdej gałęzi z węzła…
                foreach (SignalFlowBranch branch in graph.OutgoingBranches(currentNodeId))
                {
                    // …odwiedzony…
                    if (visited.Contains(branch.ToNodeId))
                    {
                        // …pomijamy…
                        continue;
                    }

                    // …dodajemy…
                    branches.Add(branch);
                    // …dalej…
                    Visit(branch.ToNodeId, gain * branch.Gain, Multiply(sign, branch.Sign));
                    // …cofamy.
                    branches.RemoveAt(branches.Count - 1);
                }
            }

            // Cofamy odwiedzenie.
            visited.Remove(currentNodeId);
            // Cofamy węzeł.
            nodeIds.RemoveAt(nodeIds.Count - 1);
        }
    }

    // Iloczyn znaków.
    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
