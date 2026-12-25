// Biblioteki: kolekcje niezmienne i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>
/// A derivation step by step: the lines of the derivation (equations read from left to right) ending with the formula of the
/// table or of a property it proves.
/// </summary>
/// <param name="Reference">What is proved: <c>T5</c>, <c>W5</c>.</param>
/// <param name="Lines">The lines of the derivation; the last side of the last line is <paramref name="Result"/>.</param>
/// <param name="Result">The final formula, as written in the table or the property, e.g. <c>1/(s − a)</c>.</param>
// Wyprowadzenie: co dowodzimy, kolejne linie i wzór końcowy.
public sealed record TheoryDerivation(string Reference, ImmutableArray<MathNode> Lines, string Result);
