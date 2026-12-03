using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>An immutable directed edge weighted by a sign and a product of block symbols.</summary>
/// <param name="Id">Stable branch identifier.</param>
/// <param name="FromNodeId">Identifier of the source node.</param>
/// <param name="ToNodeId">Identifier of the destination node.</param>
/// <param name="Gain">Product of block symbols on this branch.</param>
/// <param name="Sign">Sign applied to the product.</param>
public sealed record SignalFlowBranch(
    string Id,
    string FromNodeId,
    string ToNodeId,
    Monomial Gain,
    Sign Sign = Sign.Plus);
