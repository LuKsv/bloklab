// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>One tidying change made after a rule (docs/MATH.md §8, point 2).</summary>
/// <param name="Kind">Stable identifier: <c>single-plus-sum</c>, <c>unit-block</c>, <c>single-output-branch</c>, <c>merged-branches</c>, <c>sign-moved</c> or <c>minus-one-block</c>.</param>
/// <param name="Description">Polish sentence for the solution, naming the elements.</param>
// Czynność porządkowania: rodzaj i opis dla studenta.
public sealed record CleanupAction(string Kind, string Description);
