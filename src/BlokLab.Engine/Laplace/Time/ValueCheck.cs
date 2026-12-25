// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>The initial and the final value theorems compared with the values of the result f(t) (LTR-020).</summary>
/// <param name="Initial">W10: f(0⁺) = lim sF(s) for s → ∞.</param>
/// <param name="Final">W11: f(∞) = lim sF(s) for s → 0, with the condition on the poles of sF(s).</param>
/// <param name="AtZero">f(0⁺) read from the result.</param>
/// <param name="Limit">The limit of the result for t → ∞.</param>
/// <param name="Agrees">Whether every theorem that may be used gives the value of the result.</param>
// Sprawdzenie twierdzeń o wartości początkowej i końcowej.
public sealed record ValueCheck(ValueTheoremResult Initial, ValueTheoremResult Final, RationalFunction AtZero, TimeLimit Limit, bool Agrees);
