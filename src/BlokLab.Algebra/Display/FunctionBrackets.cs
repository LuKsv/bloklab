// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>How the argument of a <see cref="MathNode.Function"/> is bracketed.</summary>
// Typ wyliczeniowy: jakie nawiasy ma argument funkcji.
public enum FunctionBrackets
{
    /// <summary>Round brackets: sin(3t).</summary>
    // Okrągłe: sin(3t).
    Round,

    /// <summary>Curly brackets, as for the Laplace transform: ℒ{f(t)}.</summary>
    // Klamrowe, jak przy transformacie: ℒ{f(t)}.
    Curly,

    /// <summary>No brackets: sin 3t.</summary>
    // Bez nawiasów: sin 3t.
    None,
}
