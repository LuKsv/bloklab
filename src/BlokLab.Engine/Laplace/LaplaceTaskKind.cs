// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The kinds of tasks of the section „Transformata Laplace’a” (docs/STYL.md), in the order of the tool panel.</summary>
// Rodzaje zadań z transformatą.
public enum LaplaceTaskKind
{
    /// <summary>Find the original f(t) of F(s).</summary>
    // Transformata odwrotna.
    Inverse,

    /// <summary>Find the transform F(s) of f(t).</summary>
    // Transformata prosta.
    Forward,

    /// <summary>Solve a linear differential equation with constant coefficients.</summary>
    // Równanie różniczkowe.
    DifferentialEquation,

    /// <summary>Solve a system of differential equations.</summary>
    // Układ równań.
    EquationSystem,

    /// <summary>Compute a convolution.</summary>
    // Splot.
    Convolution,

    /// <summary>The initial and the final value of f(t) from F(s).</summary>
    // Wartości graniczne.
    LimitValues,
}
