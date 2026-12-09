using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Result of <see cref="SignalTest"/>.</summary>
/// <param name="Changes">Changed signals in the order of the signal flow (from the inputs on).</param>
public sealed record SignalTestResult(ImmutableArray<SignalChange> Changes)
{
    /// <summary>The changed signal nearest to the inputs along the flow, where a mistake most likely happened; null when nothing changed.</summary>
    public SignalChange? First => Changes.IsEmpty ? null : Changes[0];

    /// <summary>Whether no common signal changed.</summary>
    public bool IsUnchanged => Changes.IsEmpty;
}
