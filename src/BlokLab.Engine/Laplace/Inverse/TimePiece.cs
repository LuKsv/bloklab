// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>One interval of a result with delays (LTR-017): on Start ≤ t &lt; End (End null: to ∞) only the terms with τ ≤ Start act.</summary>
/// <param name="Start">The beginning of the interval.</param>
/// <param name="End">The end of the interval, null for the last one.</param>
/// <param name="Function">The terms acting on the interval (their steps are 1 there).</param>
// Kawałek wyniku na przedziale czasu.
public sealed record TimePiece(BigRational Start, BigRational? End, TimeExpr Function);
