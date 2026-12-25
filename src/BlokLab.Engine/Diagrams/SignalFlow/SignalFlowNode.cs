// Przestrzeń nazw modelu schematu.
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>An immutable signal node, optionally linked to the diagram element that defines it.</summary>
/// <param name="Id">Stable graph identifier.</param>
/// <param name="Name">User-visible signal name.</param>
/// <param name="Kind">Whether this node is a source, internal node, or sink.</param>
/// <param name="Element">The source diagram element, or <see langword="null"/> for a synthetic node.</param>
// Węzeł grafu: id, nazwa, rodzaj, element schematu.
public sealed record SignalFlowNode(string Id, string Name, SignalFlowNodeKind Kind, Element? Element);
