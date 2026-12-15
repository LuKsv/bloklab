namespace BlokLab.Algebra.Display;

/// <summary>How the argument of a <see cref="MathNode.Function"/> is bracketed.</summary>
public enum FunctionBrackets
{
    /// <summary>Round brackets: sin(3t).</summary>
    Round,

    /// <summary>Curly brackets, as for the Laplace transform: ℒ{f(t)}.</summary>
    Curly,

    /// <summary>No brackets: sin 3t.</summary>
    None,
}
