// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>The standard input signals of the steady-state error: their Laplace transforms are 1/s, 1/s² and 1/s³.</summary>
// Sygnał testowy (liczba to potęga 1/s w transformacie).
public enum TestSignal
{
    /// <summary>The unit step 1(t).</summary>
    // Skok 1/s.
    Step = 1,

    /// <summary>The unit ramp t.</summary>
    // Rampa 1/s².
    Ramp = 2,

    /// <summary>The unit parabola t²/2.</summary>
    // Parabola 1/s³.
    Parabola = 3,
}
