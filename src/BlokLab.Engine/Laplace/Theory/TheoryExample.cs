// Biblioteki: kolekcje niezmienne i wzory.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;

// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>A worked example of a section: the task in words and its formulas.</summary>
// Przykład do rozdziału: opis i wzory.
public sealed record TheoryExample(string Text, ImmutableArray<MathNode> Formulas);
