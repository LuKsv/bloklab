// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>A term of a function of time found in the table: the entry, its parameters in this term and the transform of the term.</summary>
/// <param name="Term">The term (with its coefficient).</param>
/// <param name="Entry">The entry of the table.</param>
/// <param name="Parameters">The parameters of the entry in this term, in the order of the table (e.g. a = −2, ω = 3).</param>
/// <param name="Image">The transform of the term: the coefficient times the entry's transform.</param>
// Dopasowanie wyrazu do pozycji tablicy z parametrami.
public sealed record TableMatch(TimeExprTerm Term, LaplaceTableEntry Entry, ImmutableArray<TableParameter> Parameters, DelayedImage Image);
