// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>One use of a property: the function, the simpler function, the parameters and both transforms.</summary>
/// <param name="Rule">The property.</param>
/// <param name="Function">The function it was used on.</param>
/// <param name="Inner">The simpler function.</param>
/// <param name="Parameters">The parameters of the property (a = −1, τ = 2).</param>
/// <param name="InnerImage">The transform of the simpler function.</param>
/// <param name="Image">The transform of the function.</param>
// Jedno użycie reguły: reguła, funkcja, część i parametry.
public sealed record RuleApplication(ILaplaceRule Rule, TimeExpr Function, TimeExpr Inner, ImmutableArray<TableParameter> Parameters, DelayedImage InnerImage, DelayedImage Image);
