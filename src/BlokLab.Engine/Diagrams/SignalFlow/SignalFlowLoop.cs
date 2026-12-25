// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>A simple directed cycle in a signal-flow graph.</summary>
/// <param name="NodeIds">Cycle nodes in traversal order, without repeating the first node.</param>
/// <param name="Branches">Cycle branches in traversal order, including the closing branch.</param>
/// <param name="Gain">Product of branch monomials.</param>
/// <param name="Sign">Product of branch signs.</param>
// Pętla: węzły, gałęzie, wzmocnienie, znak.
public sealed record SignalFlowLoop(
    ImmutableArray<string> NodeIds,
    ImmutableArray<SignalFlowBranch> Branches,
    Monomial Gain,
    Sign Sign);
