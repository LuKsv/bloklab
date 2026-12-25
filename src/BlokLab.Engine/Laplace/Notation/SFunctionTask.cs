// Przestrzeń nazw algebry.
using BlokLab.Algebra;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>A transform given in the task: <c>F(s) = …</c> or a bare expression in <c>s</c>.</summary>
/// <param name="Name">The name of the transform as typed (<c>F</c>, <c>Y</c>, <c>X</c>…); empty when the expression had none.</param>
/// <param name="Function">The rational part, in the symbol <c>s</c>, without the delay factor.</param>
/// <param name="Delay">The delay τ ≥ 0 of a factor <c>e^(−τs)</c> of the whole expression; zero when there is none.</param>
// Zadanie z funkcją s: nazwa, funkcja i opóźnienie e^(−τs).
public sealed record SFunctionTask(string Name, RationalFunction Function, BigRational Delay)
{
    /// <summary>The name of the original written in small letters (<c>F</c> → <c>f</c>, <c>Y</c> → <c>y</c>); <c>f</c> when there is no name.</summary>
    // Nazwa oryginału (mała litera).
    public string OriginalName => Name.Length == 0 ? "f" : char.ToLowerInvariant(Name[0]) + Name[1..];
}
