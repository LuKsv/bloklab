namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Classifies a signal-flow graph node by its role.</summary>
public enum SignalFlowNodeKind
{
    /// <summary>A node that represents an input signal.</summary>
    Source,

    /// <summary>A node between an input and an output signal.</summary>
    Internal,

    /// <summary>A node that represents an observed output signal.</summary>
    Sink,
}
