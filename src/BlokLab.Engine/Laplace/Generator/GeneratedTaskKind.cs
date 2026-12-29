// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>What a generated task asks for (LWZ-007).</summary>
// Rodzaj zadania z generatora.
public enum GeneratedTaskKind
{
    /// <summary>„Znajdź oryginał” of F(s).</summary>
    // Oryginał F(s) → f(t).
    Original,

    /// <summary>A linear differential equation with constant coefficients and initial conditions.</summary>
    // Równanie różniczkowe z warunkami początkowymi.
    Equation,
}
