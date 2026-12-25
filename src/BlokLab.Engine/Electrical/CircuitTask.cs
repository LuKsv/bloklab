// Biblioteki: kolekcje niezmienne, algebra i funkcje czasu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>A circuit task: the circuit, the input e(t) (or null), the initial values of the capacitors and inductors and what to compute.</summary>
/// <param name="Circuit">The circuit with its input and output.</param>
/// <param name="Forcing">The input as a function of time, e.g. <c>u0·(1 − e^(−t/(RC)))</c>; null when not given.</param>
/// <param name="InitialValues">The initial voltage of a capacitor or current of an inductor, by the name of the part; missing ones are zero.</param>
/// <param name="Questions">What to compute.</param>
// Zadanie z obwodem: obwód, wymuszenie, warunki początkowe i pytania.
public sealed record CircuitTask(Circuit Circuit, TimeExpr? Forcing, ImmutableSortedDictionary<string, RationalFunction> InitialValues, CircuitQuestion Questions)
{
    /// <summary>The initial value of a capacitor voltage or an inductor current (zero when not given).</summary>
    // Warunek początkowy elementu (zero, gdy nie podano).
    public RationalFunction InitialValue(string part) => InitialValues.TryGetValue(part, out RationalFunction? value) ? value : RationalFunction.Zero;
}
