using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>A part of a solution that starts at t = τ: <c>g(t − τ)·1(t − τ)</c> with g a sum of table entries.</summary>
/// <param name="Delay">τ &gt; 0.</param>
/// <param name="Terms">g as a sum of table entries of its own time.</param>
public sealed record ShiftedPart(BigRational Delay, ImmutableArray<ParamTimeTerm> Terms);
