// Biblioteki: niezmienne tablice, Complex i ułamki dokładne.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>A pole of N(s)/D(s) found numerically (LTR-018), with the coefficients of the residue of N(s)/D(s)·e^(st) in it.</summary>
/// <param name="Index">The number k of sₖ, from 1.</param>
/// <param name="Value">The pole in full double precision.</param>
/// <param name="Multiplicity">How many times the pole occurs.</param>
/// <param name="Coefficients">c₀ … cₙ₋₁ of the residue Σ cₘ·tᵐ·e^(sₖt), without the constant K taken out before ℒ⁻¹.</param>
/// <param name="Exact">The pole as an exact number when its factor of the denominator factors exactly, otherwise null.</param>
// Biegun przybliżony: numer, wartość, krotność, współczynniki residuum i (gdy jest) wartość dokładna.
public sealed record ApproximatePole(int Index, Complex Value, int Multiplicity, ImmutableArray<Complex> Coefficients, ExactComplex? Exact);
