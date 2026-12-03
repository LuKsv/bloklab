using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>A simple directed path through a signal-flow graph.</summary>
/// <param name="NodeIds">Node identifiers in traversal order, including both endpoints.</param>
/// <param name="Branches">Branches in traversal order.</param>
/// <param name="Gain">Product of branch monomials.</param>
/// <param name="Sign">Product of branch signs.</param>
public sealed record ForwardPath(
    ImmutableArray<string> NodeIds,
    ImmutableArray<SignalFlowBranch> Branches,
    Monomial Gain,
    Sign Sign);
