// Biblioteka funkcji wymiernych.
using BlokLab.Algebra;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>The steady-state error of a unity-feedback system for one input, found in two independent ways.</summary>
/// <param name="Signal">The input.</param>
/// <param name="ErrorTransfer">The transfer from the input to the error <c>E/U = 1/(1 + G₀)</c>.</param>
/// <param name="Stable">Whether the closed loop is asymptotically stable; null when a parameter prevents deciding.</param>
/// <param name="ByConstants">The value from the error constants (Kp, Kv, Ka).</param>
/// <param name="ByLimit">The value from the final value theorem <c>lim s·E(s)</c>.</param>
// Wynik uchybu: sygnał, E/U, stabilność i wartości z obu metod.
public sealed record SteadyStateResult(TestSignal Signal, RationalFunction ErrorTransfer, bool? Stable, SteadyStateValue ByConstants, SteadyStateValue ByLimit)
{
    /// <summary>Whether both ways gave the same.</summary>
    // Czy obie metody dały to samo.
    public bool Agree => ByConstants == ByLimit;
}
