// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>The behaviour of f(t) for t → ∞ and, when it is finite, the limit.</summary>
/// <param name="Kind">Finite, unbounded, oscillating or dependent on the parameters.</param>
/// <param name="Value">The limit for <see cref="TimeLimitKind.Finite"/>, otherwise null.</param>
// Granica funkcji czasu: rodzaj i wartość.
public sealed record TimeLimit(TimeLimitKind Kind, RationalFunction? Value);
