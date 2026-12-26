// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>The instant at which the initial conditions of an equation were given (LRR-001).</summary>
// Chwila warunków początkowych: 0⁺ albo 0⁻.
public enum ConditionInstant
{
    /// <summary>Just after the start, x(0⁺); the plain x(0) means this.</summary>
    // Tuż po chwili 0.
    AfterStart,

    /// <summary>Just before the start, x(0⁻) (before an impulse or a jump of the input acts).</summary>
    // Tuż przed chwilą 0.
    BeforeStart,
}
