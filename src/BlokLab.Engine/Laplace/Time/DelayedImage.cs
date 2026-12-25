// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>A transform <c>e^(−τs)·F(s)</c>: a rational function of s with the delay factor kept apart (W3, T15, T16).</summary>
/// <param name="Function">F(s).</param>
/// <param name="Delay">τ ≥ 0 (0: no factor).</param>
// Transformata z opóźnieniem: F(s)·e^(−τs).
public sealed record DelayedImage(RationalFunction Function, BigRational Delay);
