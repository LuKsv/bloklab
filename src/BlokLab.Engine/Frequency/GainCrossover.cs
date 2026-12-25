// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>A frequency at which the magnitude of the open loop is 0 dB, with the phase margin there.</summary>
/// <param name="Frequency">The gain crossover frequency ωc in rad/s.</param>
/// <param name="PhaseMarginDegrees">The phase margin <c>180° + arg G(jωc)</c>, taken in the range −180°…180° (negative: the closed loop is unstable when this is the only crossover).</param>
// Pulsacja odcięcia i zapas fazy.
public sealed record GainCrossover(double Frequency, double PhaseMarginDegrees);
