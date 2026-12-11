namespace BlokLab.Engine.SteadyState;

/// <summary>The standard input signals of the steady-state error: their Laplace transforms are 1/s, 1/s² and 1/s³.</summary>
public enum TestSignal
{
    /// <summary>The unit step 1(t).</summary>
    Step = 1,

    /// <summary>The unit ramp t.</summary>
    Ramp = 2,

    /// <summary>The unit parabola t²/2.</summary>
    Parabola = 3,
}
