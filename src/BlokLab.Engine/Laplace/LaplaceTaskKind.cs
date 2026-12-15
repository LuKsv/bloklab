namespace BlokLab.Engine.Laplace;

/// <summary>The kinds of tasks of the section „Transformata Laplace’a” (docs/STYL.md), in the order of the tool panel.</summary>
public enum LaplaceTaskKind
{
    /// <summary>Find the original f(t) of F(s).</summary>
    Inverse,

    /// <summary>Find the transform F(s) of f(t).</summary>
    Forward,

    /// <summary>Solve a linear differential equation with constant coefficients.</summary>
    DifferentialEquation,

    /// <summary>Solve a system of differential equations.</summary>
    EquationSystem,

    /// <summary>Compute a convolution.</summary>
    Convolution,

    /// <summary>The initial and the final value of f(t) from F(s).</summary>
    LimitValues,
}
