using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Calculates the Mason determinant and path cofactors from non-touching loop sets.</summary>
public static class LoopDeterminantCalculator
{
    /// <summary>Calculates Δ = 1 − ΣLi + ΣLiLj − … for the supplied graph loops.</summary>
    /// <param name="loops">Loops in stable graph order.</param>
    /// <returns>The exact polynomial and ordered display terms.</returns>
    public static LoopDeterminant Calculate(IEnumerable<SignalFlowLoop> loops)
    {
        ArgumentNullException.ThrowIfNull(loops);
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        ImmutableArray<ImmutableArray<SignalFlowLoop>> nonTouchingSets = NonTouchingLoopSetFinder.Find(orderedLoops);
        ImmutableArray<DeterminantTerm>.Builder terms = ImmutableArray.CreateBuilder<DeterminantTerm>();
        terms.Add(new DeterminantTerm([], Monomial.One, Sign.Plus));

        foreach (SignalFlowLoop loop in orderedLoops)
        {
            terms.Add(CreateTerm([loop], Sign.Minus));
        }

        foreach (ImmutableArray<SignalFlowLoop> loopSet in nonTouchingSets.OrderBy(set => set.Length))
        {
            terms.Add(CreateTerm(loopSet, loopSet.Length % 2 == 0 ? Sign.Plus : Sign.Minus));
        }

        Polynomial polynomial = Polynomial.FromTerms(terms.Select(term =>
            (term.Gain, term.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))));
        return new LoopDeterminant(polynomial, terms.ToImmutable());
    }

    /// <summary>Calculates one Δk cofactor per forward path, excluding every loop that touches that path.</summary>
    /// <param name="loops">All graph loops in stable order.</param>
    /// <param name="paths">Forward paths in stable order.</param>
    /// <returns>Determinants aligned by index with <paramref name="paths"/>.</returns>
    public static ImmutableArray<LoopDeterminant> CalculateForPaths(
        IEnumerable<SignalFlowLoop> loops,
        IEnumerable<ForwardPath> paths)
    {
        ArgumentNullException.ThrowIfNull(loops);
        ArgumentNullException.ThrowIfNull(paths);
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        ImmutableArray<ForwardPath> orderedPaths = [.. paths];
        ImmutableArray<LoopDeterminant>.Builder determinants = ImmutableArray.CreateBuilder<LoopDeterminant>(orderedPaths.Length);

        foreach (ForwardPath path in orderedPaths)
        {
            HashSet<string> pathNodes = path.NodeIds.ToHashSet(StringComparer.Ordinal);
            SignalFlowLoop[] eligibleLoops = [.. orderedLoops.Where(loop => !loop.NodeIds.Any(pathNodes.Contains))];
            determinants.Add(Calculate(eligibleLoops));
        }

        return determinants.ToImmutable();
    }

    private static DeterminantTerm CreateTerm(ImmutableArray<SignalFlowLoop> loops, Sign alternatingSign)
    {
        Monomial gain = Monomial.One;
        Sign sign = alternatingSign;
        foreach (SignalFlowLoop loop in loops)
        {
            gain *= loop.Gain;
            sign = Multiply(sign, loop.Sign);
        }

        return new DeterminantTerm(loops, gain, sign);
    }

    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
