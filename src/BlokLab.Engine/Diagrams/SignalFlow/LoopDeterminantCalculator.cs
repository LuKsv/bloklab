// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Calculates the Mason determinant and path cofactors from non-touching loop sets.</summary>
// Liczenie wyznacznika Δ = 1 − ΣL + ΣLL − …; klasa statyczna.
public static class LoopDeterminantCalculator
{
    /// <summary>Calculates Δ = 1 − ΣLi + ΣLiLj − … for the supplied graph loops.</summary>
    /// <param name="loops">Loops in stable graph order.</param>
    /// <returns>The exact polynomial and ordered display terms.</returns>
    // Liczy Δ dla danych pętli.
    public static LoopDeterminant Calculate(IEnumerable<SignalFlowLoop> loops)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(loops);
        // Pętle.
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        // Zbiory nie stykające się.
        ImmutableArray<ImmutableArray<SignalFlowLoop>> nonTouchingSets = NonTouchingLoopSetFinder.Find(orderedLoops);
        // Składniki.
        ImmutableArray<DeterminantTerm>.Builder terms = ImmutableArray.CreateBuilder<DeterminantTerm>();
        // Jedynka.
        terms.Add(new DeterminantTerm([], Monomial.One, Sign.Plus));

        // Dla każdej pętli…
        foreach (SignalFlowLoop loop in orderedLoops)
        {
            // …minus pętla.
            terms.Add(CreateTerm([loop], Sign.Minus));
        }

        // Dla każdego zbioru…
        foreach (ImmutableArray<SignalFlowLoop> loopSet in nonTouchingSets.OrderBy(set => set.Length))
        {
            // …znak na przemian.
            terms.Add(CreateTerm(loopSet, loopSet.Length % 2 == 0 ? Sign.Plus : Sign.Minus));
        }

        // Wielomian.
        Polynomial polynomial = Polynomial.FromTerms(terms.Select(term =>
            (term.Gain, term.Sign == Sign.Plus ? BigRational.One : new BigRational(-1))));
        // Wyznacznik.
        return new LoopDeterminant(polynomial, terms.ToImmutable());
    }

    /// <summary>Calculates one Δk cofactor per forward path, excluding every loop that touches that path.</summary>
    /// <param name="loops">All graph loops in stable order.</param>
    /// <param name="paths">Forward paths in stable order.</param>
    /// <returns>Determinants aligned by index with <paramref name="paths"/>.</returns>
    // Δk dla każdej ścieżki (pętle nie dotykające ścieżki).
    public static ImmutableArray<LoopDeterminant> CalculateForPaths(
        IEnumerable<SignalFlowLoop> loops,
        IEnumerable<ForwardPath> paths)
    {
        // Pętle nie mogą być null.
        ArgumentNullException.ThrowIfNull(loops);
        // Ścieżki nie mogą być null.
        ArgumentNullException.ThrowIfNull(paths);
        // Pętle.
        ImmutableArray<SignalFlowLoop> orderedLoops = [.. loops];
        // Ścieżki.
        ImmutableArray<ForwardPath> orderedPaths = [.. paths];
        // Wyniki.
        ImmutableArray<LoopDeterminant>.Builder determinants = ImmutableArray.CreateBuilder<LoopDeterminant>(orderedPaths.Length);

        // Dla każdej ścieżki…
        foreach (ForwardPath path in orderedPaths)
        {
            // …jej węzły…
            HashSet<string> pathNodes = path.NodeIds.ToHashSet(StringComparer.Ordinal);
            // …pętle bez wspólnych węzłów…
            SignalFlowLoop[] eligibleLoops = [.. orderedLoops.Where(loop => !loop.NodeIds.Any(pathNodes.Contains))];
            // …Δk.
            determinants.Add(Calculate(eligibleLoops));
        }

        // Wyniki.
        return determinants.ToImmutable();
    }

    // Składnik z pętli i znaku.
    private static DeterminantTerm CreateTerm(ImmutableArray<SignalFlowLoop> loops, Sign alternatingSign)
    {
        // Wzmocnienie.
        Monomial gain = Monomial.One;
        // Znak.
        Sign sign = alternatingSign;
        // Dla każdej pętli…
        foreach (SignalFlowLoop loop in loops)
        {
            // …mnożymy…
            gain *= loop.Gain;
            // …znak.
            sign = Multiply(sign, loop.Sign);
        }

        // Składnik.
        return new DeterminantTerm(loops, gain, sign);
    }

    // Iloczyn znaków.
    private static Sign Multiply(Sign left, Sign right) => left == right ? Sign.Plus : Sign.Minus;
}
