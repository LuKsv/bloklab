// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>An immutable directed edge weighted by a sign and a product of block symbols.</summary>
/// <param name="Id">Stable branch identifier.</param>
/// <param name="FromNodeId">Identifier of the source node.</param>
/// <param name="ToNodeId">Identifier of the destination node.</param>
/// <param name="Gain">Product of block symbols on this branch.</param>
/// <param name="Sign">Sign applied to the product.</param>
/// <param name="DiagramWires">Diagram wires represented by this graph branch, in signal order.</param>
/// <param name="DiagramElement">The block, summing junction, or output represented by this branch.</param>
// Gałąź grafu: id, skąd, dokąd, wzmocnienie, znak, przewody i element schematu.
public sealed record SignalFlowBranch(
    string Id,
    string FromNodeId,
    string ToNodeId,
    Monomial Gain,
    Sign Sign = Sign.Plus,
    ImmutableArray<Wire> DiagramWires = default,
    Element? DiagramElement = null);
