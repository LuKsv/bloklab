// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw grafu przepływu sygnałów (wzór Masona).
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Exact symbolic results and intermediate terms from Mason's formula.</summary>
/// <param name="InputName">Selected input name.</param>
/// <param name="OutputName">Selected output name.</param>
/// <param name="Paths">Forward paths from the selected input to the selected output.</param>
/// <param name="Loops">Simple loops in the graph.</param>
/// <param name="NonTouching">All sets of pairwise non-touching loops.</param>
/// <param name="Delta">The graph determinant Δ.</param>
/// <param name="DeltaK">One path cofactor Δk for each entry in <paramref name="Paths"/>.</param>
/// <param name="Result">Reduced transfer, zero when no path exists, or <see langword="null"/> for a singular system.</param>
/// <param name="Message">Explanation for a missing path or singular system; otherwise <see langword="null"/>.</param>
// Wynik wzoru Masona: ścieżki, pętle, pętle nie stykające się, Δ, Δk, transmitancja, komunikat.
public sealed record MasonResult(
    string InputName,
    string OutputName,
    ImmutableArray<ForwardPath> Paths,
    ImmutableArray<SignalFlowLoop> Loops,
    ImmutableArray<ImmutableArray<SignalFlowLoop>> NonTouching,
    LoopDeterminant Delta,
    ImmutableArray<LoopDeterminant> DeltaK,
    RationalFunction? Result,
    string? Message)
{
    /// <summary>The graph and diagram references used to produce this result.</summary>
    // Graf.
    public SignalFlowGraph? Graph { get; init; }

    /// <summary>True when the graph determinant is identically zero.</summary>
    // Czy układ osobliwy.
    public bool IsSingular => Result is null;

    /// <summary>Transfer after substituting assigned block and parameter values; unassigned symbols remain.</summary>
    // Wynik po podstawieniu wartości bloków.
    public RationalFunction? ValueSubstitutedResult { get; init; }

    /// <summary>Whether the symbolic result exists but Δ becomes zero after substituting the block values.</summary>
    // Czy osobliwy po podstawieniu.
    public bool IsSingularAfterSubstitution { get; init; }
}
