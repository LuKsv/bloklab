// Kolekcje niezmienne i duże liczby całkowite (maski bitowe).
using System.Collections.Immutable;
using System.Numerics;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Finds all sets of pairwise non-touching loops using arbitrary-width bit masks.</summary>
// Szukanie zbiorów pętli nie stykających się; klasa statyczna.
public static class NonTouchingLoopSetFinder
{
    /// <summary>Finds all pairwise non-touching loop sets of size two or greater.</summary>
    /// <param name="loops">Loops in their stable graph order.</param>
    /// <returns>Loop sets in backtracking order, each retaining the supplied loop order.</returns>
    // Wszystkie zbiory (co najmniej dwie pętle) bez wspólnych węzłów.
    public static ImmutableArray<ImmutableArray<SignalFlowLoop>> Find(IEnumerable<SignalFlowLoop> loops)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(loops);
        // Pętle.
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        // Pusta pozycja…
        if (orderedLoops.Any(loop => loop is null))
        {
            // …błąd.
            throw new ArgumentException("Lista pętli nie może zawierać pustych pozycji.", nameof(loops));
        }

        // Numery węzłów.
        Dictionary<string, int> nodeIndices = new(StringComparer.Ordinal);
        // Dla każdej pętli…
        foreach (SignalFlowLoop loop in orderedLoops)
        {
            // …dla każdego węzła…
            foreach (string nodeId in loop.NodeIds)
            {
                // …nowy…
                if (!nodeIndices.ContainsKey(nodeId))
                {
                    // …numer.
                    nodeIndices.Add(nodeId, nodeIndices.Count);
                }
            }
        }

        // Maska węzłów każdej pętli.
        BigInteger[] masks = orderedLoops.Select(loop => loop.NodeIds.Aggregate(
            BigInteger.Zero,
            (mask, nodeId) => mask | (BigInteger.One << nodeIndices[nodeId]))).ToArray();
        // Zbiory.
        ImmutableArray<ImmutableArray<SignalFlowLoop>>.Builder sets = ImmutableArray.CreateBuilder<ImmutableArray<SignalFlowLoop>>();
        // Wybrane pętle.
        List<SignalFlowLoop> selected = [];

        // Szukamy.
        Search(0, BigInteger.Zero);
        // Zbiory.
        return sets.ToImmutable();

        // Funkcja lokalna: dokłada pętle bez wspólnych węzłów.
        void Search(int firstCandidate, BigInteger occupiedNodes)
        {
            // Dla każdej dalszej pętli…
            for (int index = firstCandidate; index < orderedLoops.Length; index++)
            {
                // …styka się…
                if (!(masks[index] & occupiedNodes).IsZero)
                {
                    // …pomijamy.
                    continue;
                }

                // …wybieramy…
                selected.Add(orderedLoops[index]);
                // …co najmniej dwie…
                if (selected.Count >= 2)
                {
                    // …zbiór.
                    sets.Add([.. selected]);
                }

                // …dalej…
                Search(index + 1, occupiedNodes | masks[index]);
                // …cofamy.
                selected.RemoveAt(selected.Count - 1);
            }
        }
    }
}
