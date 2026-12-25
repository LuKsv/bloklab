// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>One signed monomial term in a Mason determinant expansion.</summary>
/// <param name="Loops">The non-touching loops multiplied to form this term; empty for the constant term.</param>
/// <param name="Gain">Product of the loop monomials.</param>
/// <param name="Sign">Alternating determinant sign multiplied by the loop signs.</param>
// Składnik wyznacznika Δ: pętle, wzmocnienie, znak.
public sealed record DeterminantTerm(ImmutableArray<SignalFlowLoop> Loops, Monomial Gain, Sign Sign)
{
    /// <summary>Number of loops in this term.</summary>
    // Liczba pętli w składniku.
    public int LoopCount => Loops.Length;
}
