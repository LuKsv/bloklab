// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>One elementary factor of the Bode form, with the number of times it occurs.</summary>
/// <param name="Kind">First or second order.</param>
/// <param name="Frequency">The corner frequency in rad/s: <c>|root|</c> for a first-order factor, <c>ωₙ</c> for a second-order one.</param>
/// <param name="InNumerator">True for a zero of the transfer (a lead), false for a pole (a lag).</param>
/// <param name="Multiplicity">How many times the factor occurs.</param>
/// <param name="Damping">The damping ratio ζ of a second-order factor (negative for roots in the right half-plane), otherwise null.</param>
/// <param name="RightHalfPlane">Whether the root lies in the right half-plane (the magnitude is as for the mirrored root, the phase is not).</param>
// Człon elementarny: rodzaj, częstotliwość, licznik/mianownik, krotność i tłumienie.
public sealed record BodeTerm(BodeTermKind Kind, double Frequency, bool InNumerator, int Multiplicity, double? Damping, bool RightHalfPlane)
{
    /// <summary>The change of the slope of the magnitude asymptote at the corner, in units of 20 dB per decade (±1 per first-order factor, ±2 per second-order one).</summary>
    // Zmiana nachylenia (×20 dB/dek).
    public int SlopeChange => (InNumerator ? 1 : -1) * (Kind == BodeTermKind.SecondOrder ? 2 : 1) * Multiplicity;
}
