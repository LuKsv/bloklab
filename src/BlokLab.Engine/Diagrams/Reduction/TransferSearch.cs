// Kolekcje niezmienne i pomiar czasu.
using System.Collections.Immutable;
using System.Diagnostics;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Search for moves (docs/MATH.md §8, point 4) when the simple reductions are stuck: sequences of at most
/// <see cref="ReductionOptions.MaxMoves"/> moves of branches and junction inputs, each followed by all simple
/// reductions, until one block is left. The best sequence has the fewest moves, then the fewest inverse blocks
/// <c>1/G</c>, then the fewest steps, then the earliest one in the fixed order of rules and matches. Repeated states are
/// recognised by <see cref="Diagram.StructuralKey"/>.
/// </summary>
// Szukanie przesunięć, po których schemat da się uprościć do końca; klasa statyczna.
internal static class TransferSearch
{
    // Kandydat: kroki, stan, liczba przesunięć, bloków odwrotnych, kroków, kolejność.
    private sealed record Candidate(ImmutableArray<ReductionStep> Steps, ReductionState Final, int Moves, int Inverse, int Count, ImmutableArray<int> Order);

    /// <summary>The steps from the stuck state to one block, or null when none was found within the limits.</summary>
    // Szuka najlepszego ciągu przesunięć (pogłębianie iteracyjne).
    public static (ImmutableArray<ReductionStep> Steps, ReductionState Final)? Find(ReductionState stuck, ImmutableArray<IReductionRule> simple, ImmutableArray<IReductionRule> moves, ReductionOptions options, out bool limitExceeded)
    {
        // Zegar.
        Stopwatch clock = Stopwatch.StartNew();
        // Licznik stanów.
        int states = 0;
        // Czy przekroczono limit.
        bool exceeded = false;
        // Dla rosnącej głębokości…
        for (int depth = 1; depth <= options.MaxMoves; depth++)
        {
            // …najlepszy…
            Candidate? best = null;
            // …odwiedzone…
            Dictionary<string, int> seen = [];
            // …szukamy…
            Explore(stuck, [], 0, 0, []);
            // …znaleziony…
            if (best is not null)
            {
                // …w limicie…
                limitExceeded = false;
                // …wynik.
                return (best.Steps, best.Final);
            }

            // …przekroczono…
            if (exceeded)
            {
                // …koniec.
                break;
            }

            // …funkcja lokalna: przeszukiwanie w głąb…
            void Explore(ReductionState state, ImmutableArray<ReductionStep> steps, int used, int inverse, ImmutableArray<int> order)
            {
                // …przekroczono…
                if (exceeded)
                {
                    // …koniec.
                    return;
                }

                // …numer reguły…
                int ruleIndex = 0;
                // …dla każdej reguły przesunięcia…
                foreach (IReductionRule rule in moves)
                {
                    // …numer dopasowania…
                    int matchIndex = 0;
                    // …dla każdego dopasowania…
                    foreach (RuleMatch match in rule.FindMatches(state))
                    {
                        // …limit stanów albo czasu…
                        if (++states > options.MaxStates || clock.ElapsedMilliseconds > options.TimeLimitMilliseconds)
                        {
                            // …przekroczono…
                            exceeded = true;
                            // …koniec.
                            return;
                        }

                        // …przesunięcie…
                        ReductionStep move = rule.Apply(state, match);
                        // …potem zwykłe upraszczanie…
                        (ReductionState after, ImmutableArray<ReductionStep> reduced) = ReductionEngine.Greedy(move.After, simple, state.Diagram.Elements.Length);
                        // …ścieżka…
                        ImmutableArray<ReductionStep> path = [.. steps, move, .. reduced];
                        // …koszt bloków odwrotnych…
                        int cost = inverse + (options.AvoidInverseBlocks && rule.Id is "branch-after-block" or "sum-input-before-block" ? 1 : 0);
                        // …kolejność…
                        ImmutableArray<int> where = [.. order, ruleIndex, matchIndex];
                        // …jeden blok…
                        if (ReductionEngine.IsOneBlock(after.Diagram))
                        {
                            // …kandydat…
                            Candidate candidate = new(path, after, used + 1, cost, path.Length, where);
                            // …lepszy…
                            if (best is null || Better(candidate, best))
                            {
                                // …najlepszy.
                                best = candidate;
                            }
                        }
                        // …inaczej, gdy wolno głębiej…
                        else if (used + 1 < depth)
                        {
                            // …klucz struktury…
                            string key = after.Diagram.StructuralKey();
                            // …pozostała głębokość…
                            int remaining = depth - used - 1;
                            // …nowy albo z większym zapasem…
                            if (!seen.TryGetValue(key, out int done) || done < remaining)
                            {
                                // …zapamiętujemy…
                                seen[key] = remaining;
                                // …szukamy dalej.
                                Explore(after, path, used + 1, cost, where);
                            }
                        }

                        // …następne dopasowanie.
                        matchIndex++;
                    }

                    // …następna reguła.
                    ruleIndex++;
                }
            }
        }

        // Limit.
        limitExceeded = exceeded;
        // Brak.
        return null;
    }

    // Który kandydat lepszy.
    private static bool Better(Candidate a, Candidate b)
    {
        // Mniej przesunięć…
        int byMoves = a.Moves.CompareTo(b.Moves);
        // …różne…
        if (byMoves != 0)
        {
            // …mniej lepiej.
            return byMoves < 0;
        }

        // Mniej bloków odwrotnych…
        int byInverse = a.Inverse.CompareTo(b.Inverse);
        // …różne…
        if (byInverse != 0)
        {
            // …mniej lepiej.
            return byInverse < 0;
        }

        // Mniej kroków…
        int byCount = a.Count.CompareTo(b.Count);
        // …różne…
        if (byCount != 0)
        {
            // …mniej lepiej.
            return byCount < 0;
        }

        // Wcześniejsza kolejność…
        for (int index = 0; index < Math.Min(a.Order.Length, b.Order.Length); index++)
        {
            // …różna…
            int byOrder = a.Order[index].CompareTo(b.Order[index]);
            // …różna…
            if (byOrder != 0)
            {
                // …wcześniejsza lepsza.
                return byOrder < 0;
            }
        }

        // Równe.
        return false;
    }
}
