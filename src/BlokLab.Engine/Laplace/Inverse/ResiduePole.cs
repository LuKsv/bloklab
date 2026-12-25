// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>One pole sₖ of N(s)/D(s) with its multiplicity and its residue Res[N/D·e^(st)] at sₖ (LTR-011).</summary>
/// <param name="Index">k, counted from 1 in the order of the factors of D(s).</param>
/// <param name="Value">sₖ, exact (a number, p ± q√d or σ ± jω).</param>
/// <param name="Multiplicity">nₖ.</param>
/// <param name="Coefficients">The coefficients of tᵐ in the residue (Res = Σ cₘtᵐ·e^(sₖt)).</param>
/// <param name="Original">The residue as a function of time; for a complex pole the pair σ ± jω together (2·Re), for its conjugate zero.</param>
// Biegun do residuów: numer, wartość, krotność, współczynniki.
public sealed record ResiduePole(int Index, ExactComplex Value, int Multiplicity, ImmutableArray<ExactComplex> Coefficients, TimeExpr Original);
