// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Classifies a signal-flow graph node by its role.</summary>
// Wyliczenie: rodzaj węzła grafu.
public enum SignalFlowNodeKind
{
    /// <summary>A node that represents an input signal.</summary>
    // Źródło (wejście).
    Source,

    /// <summary>A node between an input and an output signal.</summary>
    // Wewnętrzny.
    Internal,

    /// <summary>A node that represents an observed output signal.</summary>
    // Ujście (wyjście).
    Sink,
}
