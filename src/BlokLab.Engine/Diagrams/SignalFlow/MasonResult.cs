using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Exact symbolic results and intermediate terms from Mason's formula.</summary>
/// <param name="Paths">Forward paths from the selected input to the selected output.</param>
/// <param name="Loops">Simple loops in the graph.</param>
/// <param name="NonTouching">All sets of pairwise non-touching loops.</param>
/// <param name="Delta">The graph determinant Δ.</param>
/// <param name="DeltaK">One path cofactor Δk for each entry in <paramref name="Paths"/>.</param>
/// <param name="Result">Reduced input-to-output transfer function in block symbols.</param>
public sealed record MasonResult(
    ImmutableArray<ForwardPath> Paths,
    ImmutableArray<SignalFlowLoop> Loops,
    ImmutableArray<ImmutableArray<SignalFlowLoop>> NonTouching,
    LoopDeterminant Delta,
    ImmutableArray<LoopDeterminant> DeltaK,
    RationalFunction Result);
