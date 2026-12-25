// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>A frequency at which the phase of the open loop is an odd multiple of 180° (the Nyquist curve crosses the negative real axis), with the gain margin there.</summary>
/// <param name="Frequency">The phase crossover frequency ωπ in rad/s.</param>
/// <param name="GainMargin">The gain margin as a ratio <c>1/|G(jωπ)|</c>: how many times the gain may grow (less than 1: the closed loop is unstable).</param>
// Pulsacja przecięcia fazy i zapas modułu.
public sealed record PhaseCrossover(double Frequency, double GainMargin)
{
    /// <summary>The gain margin in dB, <c>−20·log₁₀|G(jωπ)|</c>.</summary>
    // Zapas modułu w dB.
    public double GainMarginDb => 20 * Math.Log10(GainMargin);
}
