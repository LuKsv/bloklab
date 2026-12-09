using System.Collections.Immutable;
using System.Diagnostics;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Search for moves (docs/MATH.md §8, point 4) when the simple reductions are stuck: sequences of at most
/// <see cref="ReductionOptions.MaxMoves"/> moves of branches and junction inputs, each followed by all simple
/// reductions, until one block is left. The best sequence has the fewest moves, then the fewest inverse blocks
/// <c>1/G</c>, then the fewest steps, then the earliest one in the fixed order of rules and matches. Repeated states are
/// recognised by <see cref="Diagram.StructuralKey"/>.
/// </summary>
internal static class TransferSearch
{
    private sealed record Candidate(ImmutableArray<ReductionStep> Steps, ReductionState Final, int Moves, int Inverse, int Count, ImmutableArray<int> Order);

    /// <summary>The steps from the stuck state to one block, or null when none was found within the limits.</summary>
    public static (ImmutableArray<ReductionStep> Steps, ReductionState Final)? Find(ReductionState stuck, ImmutableArray<IReductionRule> simple, ImmutableArray<IReductionRule> moves, ReductionOptions options, out bool limitExceeded)
    {
        Stopwatch clock = Stopwatch.StartNew();
        int states = 0;
        bool exceeded = false;
        for (int depth = 1; depth <= options.MaxMoves; depth++)
        {
            Candidate? best = null;
            Dictionary<string, int> seen = [];
            Explore(stuck, [], 0, 0, []);
            if (best is not null)
            {
                limitExceeded = false;
                return (best.Steps, best.Final);
            }

            if (exceeded)
            {
                break;
            }

            void Explore(ReductionState state, ImmutableArray<ReductionStep> steps, int used, int inverse, ImmutableArray<int> order)
            {
                if (exceeded)
                {
                    return;
                }

                int ruleIndex = 0;
                foreach (IReductionRule rule in moves)
                {
                    int matchIndex = 0;
                    foreach (RuleMatch match in rule.FindMatches(state))
                    {
                        if (++states > options.MaxStates || clock.ElapsedMilliseconds > options.TimeLimitMilliseconds)
                        {
                            exceeded = true;
                            return;
                        }

                        ReductionStep move = rule.Apply(state, match);
                        (ReductionState after, ImmutableArray<ReductionStep> reduced) = ReductionEngine.Greedy(move.After, simple, state.Diagram.Elements.Length);
                        ImmutableArray<ReductionStep> path = [.. steps, move, .. reduced];
                        int cost = inverse + (options.AvoidInverseBlocks && rule.Id is "branch-after-block" or "sum-input-before-block" ? 1 : 0);
                        ImmutableArray<int> where = [.. order, ruleIndex, matchIndex];
                        if (ReductionEngine.IsOneBlock(after.Diagram))
                        {
                            Candidate candidate = new(path, after, used + 1, cost, path.Length, where);
                            if (best is null || Better(candidate, best))
                            {
                                best = candidate;
                            }
                        }
                        else if (used + 1 < depth)
                        {
                            string key = after.Diagram.StructuralKey();
                            int remaining = depth - used - 1;
                            if (!seen.TryGetValue(key, out int done) || done < remaining)
                            {
                                seen[key] = remaining;
                                Explore(after, path, used + 1, cost, where);
                            }
                        }

                        matchIndex++;
                    }

                    ruleIndex++;
                }
            }
        }

        limitExceeded = exceeded;
        return null;
    }

    private static bool Better(Candidate a, Candidate b)
    {
        int byMoves = a.Moves.CompareTo(b.Moves);
        if (byMoves != 0)
        {
            return byMoves < 0;
        }

        int byInverse = a.Inverse.CompareTo(b.Inverse);
        if (byInverse != 0)
        {
            return byInverse < 0;
        }

        int byCount = a.Count.CompareTo(b.Count);
        if (byCount != 0)
        {
            return byCount < 0;
        }

        for (int index = 0; index < Math.Min(a.Order.Length, b.Order.Length); index++)
        {
            int byOrder = a.Order[index].CompareTo(b.Order[index]);
            if (byOrder != 0)
            {
                return byOrder < 0;
            }
        }

        return false;
    }
}
