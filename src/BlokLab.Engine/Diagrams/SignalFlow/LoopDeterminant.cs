using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>A Mason determinant both as an exact polynomial and as ordered display terms.</summary>
/// <param name="Polynomial">Exact determinant polynomial in block symbols.</param>
/// <param name="Terms">Constant and signed terms in display order.</param>
public sealed record LoopDeterminant(Polynomial Polynomial, ImmutableArray<DeterminantTerm> Terms);
