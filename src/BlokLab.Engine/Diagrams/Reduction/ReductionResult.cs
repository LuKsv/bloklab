// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>The outcome of a reduction: every step, the last state and, when it ended in one block, the transfer function.</summary>
/// <param name="Steps">Steps in order.</param>
/// <param name="Final">State after the last step.</param>
/// <param name="IsComplete">True when only one block between the input and the output is left.</param>
/// <param name="Transfer">The transfer function in atoms of the original blocks; null while incomplete or when singular.</param>
// Wynik przekształceń: kroki, stan końcowy, czy do końca, transmitancja.
public sealed record ReductionResult(
    ImmutableArray<ReductionStep> Steps,
    ReductionState Final,
    bool IsComplete,
    RationalFunction? Transfer)
{
    /// <summary>True when the search of moves stopped at its limit of states or time.</summary>
    // Czy przekroczono limit.
    public bool LimitExceeded { get; init; }

    /// <summary>True when the reduction did not finish and <see cref="Transfer"/> comes from Mason's formula.</summary>
    // Czy wynik policzono wzorem Masona.
    public bool UsedMasonFallback { get; init; }

    /// <summary>The message shown when Mason's formula had to be used (docs/MATH.md §8, point 6).</summary>
    // Komunikat, gdy użyto Masona.
    public const string FallbackMessage = "Nie znalazłem klasycznej drogi przekształceń, wynik policzony wzorem Masona.";
}
