// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>The state after tidying and what the tidying did.</summary>
/// <param name="State">State after tidying (the same object when nothing needed tidying).</param>
/// <param name="Actions">What was done, in order.</param>
/// <param name="Added">Ids of elements the tidying added.</param>
/// <param name="Removed">Ids of elements the tidying removed.</param>
/// <param name="Changed">Ids of elements the tidying changed (a sign moved to another junction input).</param>
// Wynik porządkowania: nowy stan, czynności, dodane, usunięte i zmienione elementy.
public sealed record CleanupResult(
    ReductionState State,
    ImmutableArray<CleanupAction> Actions,
    ImmutableArray<string> Added,
    ImmutableArray<string> Removed,
    ImmutableArray<string> Changed);
