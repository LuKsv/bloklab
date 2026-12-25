// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Result of <see cref="SignalTest"/>.</summary>
/// <param name="Changes">Changed signals in the order of the signal flow (from the inputs on).</param>
// Wynik testu sygnałów: lista zmian.
public sealed record SignalTestResult(ImmutableArray<SignalChange> Changes)
{
    /// <summary>The changed signal nearest to the inputs along the flow, where a mistake most likely happened; null when nothing changed.</summary>
    // Pierwsza zmiana.
    public SignalChange? First => Changes.IsEmpty ? null : Changes[0];

    /// <summary>Whether no common signal changed.</summary>
    // Czy bez zmian.
    public bool IsUnchanged => Changes.IsEmpty;
}
