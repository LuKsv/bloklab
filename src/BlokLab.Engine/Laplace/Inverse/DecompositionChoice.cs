// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>The method chosen for F(s) by <see cref="DecompositionStrategy"/>, the rule that chose it and why (LTR-022).</summary>
/// <param name="Method">The method.</param>
/// <param name="Rule">The number of the rule in docs/MATH.md §12.8 (1–6).</param>
/// <param name="Reason">Why, in Polish, as it is shown in the solution.</param>
/// <param name="TableEntry">The number of the table entry for <see cref="InverseMethod.Table"/>, otherwise null.</param>
/// <param name="Alternatives">Other methods that work for F(s): the second method of the check and the choice of the user.</param>
// Wybrana metoda rozkładu z uzasadnieniem.
public sealed record DecompositionChoice(InverseMethod Method, int Rule, string Reason, int? TableEntry, ImmutableArray<InverseMethod> Alternatives);
