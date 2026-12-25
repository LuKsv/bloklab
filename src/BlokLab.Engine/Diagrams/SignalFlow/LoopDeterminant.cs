// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>A Mason determinant both as an exact polynomial and as ordered display terms.</summary>
/// <param name="Polynomial">Exact determinant polynomial in block symbols.</param>
/// <param name="Terms">Constant and signed terms in display order.</param>
// Wyznacznik Δ: wielomian i składniki.
public sealed record LoopDeterminant(Polynomial Polynomial, ImmutableArray<DeterminantTerm> Terms);
