// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The transform of one term: the entry of the table reached at the end and the properties used on the way, from the
/// innermost (the one next to the table) to the term itself; no properties when the term is in the table.
/// </summary>
/// <param name="Term">The term.</param>
/// <param name="Base">The entry of the table for the simplest function.</param>
/// <param name="Rules">The properties, innermost first.</param>
/// <param name="Image">The transform of the term.</param>
// Transformata wyrazu: pozycja tablicy, użyte reguły i wynik.
public sealed record TermTransform(TimeExprTerm Term, TableMatch Base, ImmutableArray<RuleApplication> Rules, DelayedImage Image);
